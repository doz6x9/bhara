using Bhara.Core.Models;
using ClosedXML.Excel;

namespace Bhara.Core.Excel;

/// <summary>
/// Writes a <see cref="Book"/> back into the workbook it was read from.
/// Rows are updated in place, so the landlord's extra columns, colours and bad rows are kept.
/// </summary>
internal static class ExcelWriter
{
    private static readonly XLColor HeaderFill = XLColor.FromHtml("#E3F1E6");
    private const string DateFormat = "dd/mm/yyyy";
    private const string MoneyFormat = "#,##0";

    public static void CreateNew(string path)
    {
        using var wb = new XLWorkbook();
        var book = new Book();
        book.Contract.AddRange(ContractFiller.DefaultParagraphs);
        Sync(wb, book);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        File.WriteAllBytes(path, ms.ToArray());
    }

    public static void Sync(XLWorkbook wb, Book book)
    {
        SyncTenants(wb, book);
        SyncPayments(wb, book);
        SyncSettings(wb, book);
        SyncContract(wb, book);
    }

    /// <summary>Gets (or creates) the sheet and adds any missing headers at the end of row 1.</summary>
    private static (IXLWorksheet Ws, Dictionary<string, int> Col) Sheet(XLWorkbook wb, string name, Col[] schema)
    {
        if (!wb.Worksheets.TryGetWorksheet(name, out var ws))
        {
            ws = wb.Worksheets.Add(name);
            ws.SheetView.FreezeRows(1);
        }

        var headers = ExcelReader.HeaderMap(ws);
        var next = (ws.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0) + 1;
        var cols = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var c in schema)
        {
            if (!headers.TryGetValue(c.Header, out var n))
            {
                n = next++;
                var column = ws.Column(n);
                column.Width = c.Width;
                if (c.Type == ColType.Date) column.Style.NumberFormat.Format = DateFormat;
                if (c.Type == ColType.Number) column.Style.NumberFormat.Format = MoneyFormat;
                if (c.Key == "text") column.Style.Alignment.WrapText = true;

                var header = ws.Cell(1, n);
                header.Value = c.Header;
                header.Style.Font.Bold = true;
                header.Style.Fill.BackgroundColor = HeaderFill;
                header.Style.NumberFormat.Format = "@";
            }
            cols[c.Key] = n;
        }
        return (ws, cols);
    }

    private static void SyncTenants(XLWorkbook wb, Book book)
    {
        var (ws, col) = Sheet(wb, Schema.TenantsSheet, Schema.TenantCols);
        var next = ExcelReader.LastRow(ws) + 1;
        foreach (var t in book.Tenants)
        {
            if (t.Row <= 0) t.Row = next++;
            var row = ws.Row(t.Row);
            SetText(row.Cell(col["id"]), t.Id);
            SetText(row.Cell(col["name"]), t.Name);
            SetText(row.Cell(col["father"]), t.FatherName);
            SetText(row.Cell(col["mother"]), t.MotherName);
            SetText(row.Cell(col["phone"]), t.Phone);
            SetText(row.Cell(col["email"]), t.Email);
            SetText(row.Cell(col["nid"]), t.Nid);
            SetText(row.Cell(col["unit"]), t.Unit);
            SetMoney(row.Cell(col["rent"]), t.Rent);
            if (t.Deposit > 0) SetMoney(row.Cell(col["deposit"]), t.Deposit); else SetText(row.Cell(col["deposit"]), null);
            SetDate(row.Cell(col["start"]), t.Start);
            SetText(row.Cell(col["address"]), t.Address);
            SetText(row.Cell(col["status"]), Labels.Status(t.Status));
            SetDate(row.Cell(col["movedOut"]), t.Status == TenantStatus.MovedOut ? t.MovedOut : null);
            SetText(row.Cell(col["note"]), t.Note);
        }
    }

    private static void SyncPayments(XLWorkbook wb, Book book)
    {
        var (ws, col) = Sheet(wb, Schema.PaymentsSheet, Schema.PaymentCols);

        // Delete removed rows from the bottom up, then shift the row numbers of the rows below.
        foreach (var deleted in book.DeletedPaymentRows.Distinct().OrderByDescending(r => r))
        {
            ws.Row(deleted).Delete();
            foreach (var p in book.Payments.Where(p => p.Row > deleted)) p.Row--;
        }
        book.DeletedPaymentRows.Clear();

        var next = ExcelReader.LastRow(ws) + 1;
        foreach (var p in book.Payments)
        {
            if (p.Row <= 0) p.Row = next++;
            var row = ws.Row(p.Row);
            SetPlainNumber(row.Cell(col["receipt"]), p.ReceiptNo);
            SetText(row.Cell(col["tenantId"]), p.TenantId);
            SetText(row.Cell(col["tenantName"]), p.TenantName);
            SetText(row.Cell(col["month"]), p.Month.ToString());
            SetMoney(row.Cell(col["amount"]), p.Amount);
            SetDate(row.Cell(col["paidOn"]), p.PaidOn);
            SetText(row.Cell(col["method"]), Labels.Method(p.Method));
            SetText(row.Cell(col["note"]), p.Note);
        }
    }

    private static void SyncSettings(XLWorkbook wb, Book book)
    {
        var (ws, col) = Sheet(wb, Schema.SettingsSheet, Schema.SettingsCols);
        var rowByLabel = new Dictionary<string, int>(StringComparer.Ordinal);
        var last = ExcelReader.LastRow(ws);
        for (var r = 2; r <= last; r++)
        {
            var label = Cells.Text(ws.Cell(r, col["key"]));
            if (label.Length > 0) rowByLabel.TryAdd(label, r);
        }

        var next = last + 1;
        var s = book.Settings;
        foreach (var (key, label) in Schema.SettingRows)
        {
            if (!rowByLabel.TryGetValue(label, out var r))
            {
                r = next++;
                SetText(ws.Cell(r, col["key"]), label);
            }
            var cell = ws.Cell(r, col["value"]);
            switch (key)
            {
                case "landlordName": SetText(cell, s.LandlordName); break;
                case "landlordPhone": SetText(cell, s.LandlordPhone); break;
                case "houseName": SetText(cell, s.HouseName); break;
                case "houseAddress": SetText(cell, s.HouseAddress); break;
                case "nextReceipt": SetPlainNumber(cell, s.NextReceiptNo); break;
            }
        }
    }

    private static void SyncContract(XLWorkbook wb, Book book)
    {
        var (ws, col) = Sheet(wb, Schema.ContractSheet, Schema.ContractCols);
        var c = col["text"];
        var last = ExcelReader.LastRow(ws);
        for (var r = 2; r <= last; r++) SetText(ws.Cell(r, c), null);
        for (var i = 0; i < book.Contract.Count; i++)
        {
            var cell = ws.Cell(i + 2, c);
            SetText(cell, book.Contract[i]);
            cell.Style.Alignment.WrapText = true;
        }
    }

    private static bool IsGeneral(IXLCell cell) =>
        cell.Style.NumberFormat.NumberFormatId == 0 && string.IsNullOrEmpty(cell.Style.NumberFormat.Format);

    private static void SetText(IXLCell cell, string? value)
    {
        if (string.IsNullOrEmpty(value)) cell.Value = Blank.Value;
        else cell.Value = value;
    }

    private static void SetMoney(IXLCell cell, long value)
    {
        var general = IsGeneral(cell);
        cell.Value = (double)value;
        if (general) cell.Style.NumberFormat.Format = MoneyFormat;
    }

    private static void SetPlainNumber(IXLCell cell, long value) => cell.Value = (double)value;

    private static void SetDate(IXLCell cell, DateOnly? value)
    {
        if (value is null)
        {
            cell.Value = Blank.Value;
            return;
        }
        var general = IsGeneral(cell);
        cell.Value = value.Value.ToDateTime(TimeOnly.MinValue);
        if (general || cell.Style.NumberFormat.NumberFormatId == 14) cell.Style.NumberFormat.Format = DateFormat;
    }
}
