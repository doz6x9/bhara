using System.Globalization;
using System.Text.RegularExpressions;
using Bhara.Core.Models;
using ClosedXML.Excel;

namespace Bhara.Core.Excel;

/// <summary>Reads the workbook into a <see cref="Book"/>. Bad rows are skipped and listed as warnings, never changed.</summary>
public static class ExcelReader
{
    public static Book Read(XLWorkbook wb)
    {
        var book = new Book();
        ReadSettings(wb, book);
        ReadContract(wb, book);
        ReadTenants(wb, book);
        ReadPayments(wb, book);
        return book;
    }

    /// <summary>Header text in row 1 → column number.</summary>
    internal static Dictionary<string, int> HeaderMap(IXLWorksheet ws)
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var cell in ws.Row(1).CellsUsed())
        {
            var header = Cells.Text(cell);
            if (header.Length > 0) map.TryAdd(header, cell.Address.ColumnNumber);
        }
        return map;
    }

    /// <summary>Schema key → column number. Throws if a required header is missing.</summary>
    internal static Dictionary<string, int> Columns(IXLWorksheet ws, Col[] schema)
    {
        var headers = HeaderMap(ws);
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var col in schema)
        {
            if (headers.TryGetValue(col.Header, out var n)) result[col.Key] = n;
            else if (col.Required)
                throw new ExcelFormatException($"এক্সেল ফাইলের \"{ws.Name}\" শিটে \"{col.Header}\" কলামটি পাওয়া যায়নি। কলামের নাম ঠিক করে আবার চেষ্টা করুন।");
        }
        return result;
    }

    internal static int LastRow(IXLWorksheet ws) => ws.LastRowUsed()?.RowNumber() ?? 1;

    private static IXLWorksheet? Sheet(XLWorkbook wb, string name) =>
        wb.Worksheets.TryGetWorksheet(name, out var ws) ? ws : null;

    private static string RowLabel(string sheet, int row) =>
        $"\"{sheet}\" শিটের {Bangla.ToBanglaDigits(row)} নম্বর সারি";

    private static void ReadSettings(XLWorkbook wb, Book book)
    {
        var ws = Sheet(wb, Schema.SettingsSheet);
        if (ws is null) return;
        var col = Columns(ws, Schema.SettingsCols);
        var s = book.Settings;

        for (var r = 2; r <= LastRow(ws); r++)
        {
            var label = Cells.Text(ws.Cell(r, col["key"]));
            var valueCell = ws.Cell(r, col["value"]);
            var value = Cells.Text(valueCell);
            switch (Schema.SettingRows.FirstOrDefault(x => x.Label == label).Key)
            {
                case "landlordName": s.LandlordName = value; break;
                case "landlordPhone": s.LandlordPhone = value; break;
                case "houseName": s.HouseName = value; break;
                case "houseAddress": s.HouseAddress = value; break;
                case "nextReceipt":
                    if (Cells.TryNumber(valueCell, out var next) && next > 0) s.NextReceiptNo = (int)next;
                    break;
            }
        }
    }

    private static void ReadContract(XLWorkbook wb, Book book)
    {
        var ws = Sheet(wb, Schema.ContractSheet);
        if (ws is null) return;
        var col = Columns(ws, Schema.ContractCols)["text"];
        for (var r = 2; r <= LastRow(ws); r++)
        {
            var text = Cells.Text(ws.Cell(r, col));
            if (text.Length > 0) book.Contract.Add(text);
        }
    }

    private static void ReadTenants(XLWorkbook wb, Book book)
    {
        var ws = Sheet(wb, Schema.TenantsSheet);
        if (ws is null) return;
        var col = Columns(ws, Schema.TenantCols);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var r = 2; r <= LastRow(ws); r++)
        {
            var row = ws.Row(r);
            string T(string key) => col.TryGetValue(key, out var n) ? Cells.Text(row.Cell(n)) : "";
            IXLCell? C(string key) => col.TryGetValue(key, out var n) ? row.Cell(n) : null;

            if (col.Values.All(n => Cells.IsBlank(row.Cell(n)))) continue;

            var label = RowLabel(Schema.TenantsSheet, r);
            var id = T("id");
            var idMatch = Regex.Match(id, @"^[Tt](\d+)$");
            if (idMatch.Success && int.TryParse(idMatch.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var idNumber))
                book.MaxTenantNumber = Math.Max(book.MaxTenantNumber, idNumber);

            if (id.Length == 0) { book.Warnings.Add($"{label}: আইডি নেই।"); continue; }
            if (!seen.Add(id)) { book.Warnings.Add($"{label}: আইডি \"{id}\" দুইবার আছে।"); continue; }

            var name = T("name");
            if (name.Length == 0) { book.Warnings.Add($"{label}: নাম নেই।"); continue; }
            if (!Cells.TryNumber(C("rent")!, out var rent) || rent < 0) { book.Warnings.Add($"{label}: মাসিক ভাড়া সঠিক নয়।"); continue; }
            if (!Cells.TryDate(C("start")!, out var start)) { book.Warnings.Add($"{label}: শুরুর তারিখ সঠিক নয়।"); continue; }

            long deposit = 0;
            if (C("deposit") is { } depCell && !Cells.IsBlank(depCell) && (!Cells.TryNumber(depCell, out deposit) || deposit < 0))
                deposit = 0;

            DateOnly? movedOut = C("movedOut") is { } moCell && Cells.TryDate(moCell, out var mo) ? mo : null;

            book.Tenants.Add(new Tenant
            {
                Row = r,
                Id = id,
                Name = name,
                FatherName = T("father"),
                MotherName = T("mother"),
                Phone = T("phone"),
                Email = T("email"),
                Nid = T("nid"),
                Unit = T("unit"),
                Rent = rent,
                Deposit = deposit,
                Start = start,
                Address = T("address"),
                Status = Labels.ParseStatus(T("status")),
                MovedOut = movedOut,
                Note = T("note"),
            });
        }
    }

    private static void ReadPayments(XLWorkbook wb, Book book)
    {
        var ws = Sheet(wb, Schema.PaymentsSheet);
        if (ws is null) return;
        var col = Columns(ws, Schema.PaymentCols);
        var seen = new HashSet<int>();

        for (var r = 2; r <= LastRow(ws); r++)
        {
            var row = ws.Row(r);
            string T(string key) => col.TryGetValue(key, out var n) ? Cells.Text(row.Cell(n)) : "";
            IXLCell C(string key) => row.Cell(col[key]);

            if (col.Values.All(n => Cells.IsBlank(row.Cell(n)))) continue;

            var label = RowLabel(Schema.PaymentsSheet, r);
            if (!Cells.TryNumber(C("receipt"), out var receiptNo) || receiptNo <= 0 || receiptNo > int.MaxValue)
            {
                book.Warnings.Add($"{label}: রসিদ নং সঠিক নয়।");
                continue;
            }
            book.MaxReceiptNo = Math.Max(book.MaxReceiptNo, (int)receiptNo);
            if (!seen.Add((int)receiptNo)) { book.Warnings.Add($"{label}: রসিদ নং {Bangla.ToBanglaDigits(receiptNo)} দুইবার আছে।"); continue; }

            var tenantId = T("tenantId");
            var tenant = book.FindTenant(tenantId);
            if (tenant is null) { book.Warnings.Add($"{label}: ভাড়াটিয়া আইডি \"{tenantId}\" পাওয়া যায়নি।"); continue; }
            if (!Cells.TryMonth(C("month"), out var month)) { book.Warnings.Add($"{label}: ভাড়ার মাস সঠিক নয়।"); continue; }
            if (!Cells.TryNumber(C("amount"), out var amount) || amount <= 0) { book.Warnings.Add($"{label}: টাকার পরিমাণ সঠিক নয়।"); continue; }
            if (!Cells.TryDate(C("paidOn"), out var paidOn)) { book.Warnings.Add($"{label}: জমার তারিখ সঠিক নয়।"); continue; }

            book.Payments.Add(new Payment
            {
                Row = r,
                ReceiptNo = (int)receiptNo,
                TenantId = tenant.Id,
                TenantName = T("tenantName") is { Length: > 0 } n ? n : tenant.Name,
                Month = month,
                Amount = amount,
                PaidOn = paidOn,
                Method = Labels.ParseMethod(T("method")),
                Note = T("note"),
            });
        }
    }
}
