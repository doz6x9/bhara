using Bhara.Core;
using Bhara.Core.Excel;
using Bhara.Core.Models;
using ClosedXML.Excel;

namespace Bhara.Tests;

/// <summary>Round-trip and safety tests on a real .xlsx file in a temp folder (technical design §13).</summary>
public sealed class ExcelStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "bhara-tests-" + Guid.NewGuid().ToString("N"));
    private readonly AppPaths _paths;
    private readonly BackupService _backup;
    private readonly ExcelStore _store;

    public ExcelStoreTests()
    {
        Directory.CreateDirectory(_dir);
        _paths = new AppPaths(_dir);
        _backup = new BackupService(_paths.BackupDir, keep: 3);
        _store = new ExcelStore(_paths.ExcelFile, _backup);
        _store.CreateIfMissing();
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* temp */ }
    }

    private Tenant AddTenant(string name = "রহিম উদ্দিন", long rent = 12000) =>
        _store.Mutate(b => b.AddTenant(new Tenant
        {
            Name = name,
            FatherName = "আব্দুল করিম",
            MotherName = "রহিমা বেগম",
            Email = "rahim@example.com",
            Phone = "01712345678",
            Rent = rent,
            Deposit = 24000,
            Start = new DateOnly(2026, 10, 1),
            Unit = "৩-বি",
        }));

    private Payment AddPayment(string tenantId, int month = 12, long amount = 12000) =>
        _store.Mutate(b => b.AddPayment(new Payment
        {
            TenantId = tenantId,
            TenantName = b.FindTenant(tenantId)!.Name,
            Month = new YearMonth(2026, month),
            Amount = amount,
            PaidOn = new DateOnly(2026, 12, 20),
            Method = PaymentMethod.Bkash,
        }));

    [Fact]
    public void New_file_has_bangla_sheets_and_sample_contract()
    {
        using var wb = new XLWorkbook(_paths.ExcelFile);
        Assert.Equal(
            new[] { Schema.TenantsSheet, Schema.PaymentsSheet, Schema.SettingsSheet, Schema.ContractSheet },
            wb.Worksheets.Select(w => w.Name).ToArray());
        var book = _store.Load();
        Assert.Equal(ContractFiller.DefaultParagraphs.Count, book.Contract.Count);
        Assert.Equal(1, book.Settings.NextReceiptNo);
    }

    [Fact]
    public void Round_trip_tenant_and_payment()
    {
        var t = AddTenant();
        Assert.Equal("T001", t.Id);
        var p = AddPayment(t.Id);
        Assert.Equal(1, p.ReceiptNo);

        // A fresh store reads the same data back from disk.
        var book = new ExcelStore(_paths.ExcelFile, _backup).Load();
        var t2 = Assert.Single(book.Tenants);
        Assert.Equal("রহিম উদ্দিন", t2.Name);
        Assert.Equal("আব্দুল করিম", t2.FatherName);
        Assert.Equal("রহিমা বেগম", t2.MotherName);
        Assert.Equal("rahim@example.com", t2.Email);
        Assert.Equal("01712345678", t2.Phone);
        Assert.Equal(12000, t2.Rent);
        Assert.Equal(new DateOnly(2026, 10, 1), t2.Start);
        var p2 = Assert.Single(book.Payments);
        Assert.Equal(new YearMonth(2026, 12), p2.Month);
        Assert.Equal(PaymentMethod.Bkash, p2.Method);
        Assert.Equal(2, book.Settings.NextReceiptNo);
        Assert.Empty(book.Warnings);
    }

    [Fact]
    public void Extra_columns_colours_and_bad_rows_survive_a_save()
    {
        var t = AddTenant();

        // The landlord edits the file in Excel: adds a column, colours a cell, adds a broken row.
        using (var wb = new XLWorkbook(_paths.ExcelFile))
        {
            var ws = wb.Worksheet(Schema.TenantsSheet);
            var extraCol = ws.Row(1).LastCellUsed()!.Address.ColumnNumber + 1;
            ws.Cell(1, extraCol).Value = "গাড়ির নম্বর";
            ws.Cell(2, extraCol).Value = "ঢাকা-গ-১২৩৪";
            ws.Cell(2, 2).Style.Fill.BackgroundColor = XLColor.Yellow;
            ws.Cell(3, 1).Value = "T050";          // row with an ID but no name: a "bad row"
            ws.Cell(3, 9).Value = 5000;
            wb.Save();
        }

        var loaded = _store.Load();
        Assert.Single(loaded.Tenants);
        Assert.Single(loaded.Warnings);
        Assert.Equal(50, loaded.MaxTenantNumber);  // the bad row's ID is still never reused

        var t2 = _store.Mutate(b => b.AddTenant(new Tenant { Name = "করিম মিয়া", Rent = 8000, Start = new DateOnly(2026, 12, 1) }));
        Assert.Equal("T051", t2.Id);
        _store.Mutate(b => b.FindTenant(t.Id)!.Phone = "01800000000");

        using var after = new XLWorkbook(_paths.ExcelFile);
        var sheet = after.Worksheet(Schema.TenantsSheet);
        var col = ExcelReader.HeaderMap(sheet);
        Assert.Equal("ঢাকা-গ-১২৩৪", sheet.Cell(2, col["গাড়ির নম্বর"]).GetText());
        Assert.Equal(XLColor.Yellow, sheet.Cell(2, 2).Style.Fill.BackgroundColor);
        Assert.Equal("T050", sheet.Cell(3, 1).GetText());
        Assert.Equal("01800000000", sheet.Cell(2, col["ফোন"]).GetText());
        Assert.Equal("T051", sheet.Cell(4, 1).GetText());
    }

    [Fact]
    public void Saving_while_excel_has_the_file_open_is_refused_and_changes_nothing()
    {
        var t = AddTenant();
        var before = File.ReadAllBytes(_paths.ExcelFile);

        // Excel opens the file for read/write and lets others only read it.
        using (new FileStream(_paths.ExcelFile, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
        {
            Assert.Throws<ExcelLockedException>(() => AddPayment(t.Id));
            // Reading still works while Excel has it open.
            Assert.Single(new ExcelStore(_paths.ExcelFile, _backup).Load().Tenants);
        }

        Assert.Equal(before, File.ReadAllBytes(_paths.ExcelFile));
        Assert.Equal(1, AddPayment(t.Id).ReceiptNo);   // works again once closed
    }

    [Fact]
    public void Detects_changes_made_outside_the_app()
    {
        AddTenant();
        _store.Load();
        Assert.False(_store.ChangedOnDisk());

        Thread.Sleep(50);
        using (var wb = new XLWorkbook(_paths.ExcelFile))
        {
            wb.Worksheet(Schema.TenantsSheet).Cell(2, 5).Value = "01999999999";
            wb.Save();
        }

        Assert.True(_store.ChangedOnDisk());
        Assert.Equal("01999999999", _store.Load().Tenants[0].Phone);
    }

    [Fact]
    public void Deleted_payment_numbers_are_not_reused()
    {
        var t = AddTenant();
        AddPayment(t.Id, 10);
        AddPayment(t.Id, 11);
        var third = AddPayment(t.Id, 12);
        _store.Mutate(b => Assert.True(b.RemovePayment(2)));
        _store.Mutate(b => Assert.True(b.RemovePayment(third.ReceiptNo)));

        var book = _store.Load();
        Assert.Equal(new[] { 1 }, book.Payments.Select(p => p.ReceiptNo).ToArray());
        Assert.Equal(4, AddPayment(t.Id, 11).ReceiptNo);
    }

    [Fact]
    public void Backups_are_made_before_each_save_and_pruned()
    {
        var t = AddTenant();
        for (var i = 0; i < 5; i++)
        {
            AddPayment(t.Id, 10 + (i % 3));
            Thread.Sleep(1100); // backups are named by the second
        }
        Assert.Equal(3, _backup.ExcelBackups().Count);
    }

    [Fact]
    public void Missing_required_header_is_reported_by_name()
    {
        using (var wb = new XLWorkbook(_paths.ExcelFile))
        {
            wb.Worksheet(Schema.TenantsSheet).Cell(1, 2).Value = "নাম২";
            wb.Save();
        }
        var ex = Assert.Throws<ExcelFormatException>(() => _store.Load());
        Assert.Contains("\"নাম\"", ex.Message);
    }

    [Fact]
    public void Reads_values_typed_by_hand_in_excel()
    {
        using (var wb = new XLWorkbook(_paths.ExcelFile))
        {
            var ws = wb.Worksheet(Schema.TenantsSheet);
            ws.Cell(2, 1).Value = "T001";
            ws.Cell(2, 2).Value = "সুমি";
            ws.Cell(2, 9).Value = "১০,০০০";          // Bangla digits as text
            ws.Cell(2, 11).Value = "০১/১১/২০২৬";      // Bangla date as text
            var pay = wb.Worksheet(Schema.PaymentsSheet);
            pay.Cell(2, 1).Value = 7;
            pay.Cell(2, 2).Value = "T001";
            pay.Cell(2, 4).Value = new DateTime(2026, 11, 1);   // month typed as an Excel date
            pay.Cell(2, 5).Value = 10000;
            pay.Cell(2, 6).Value = "05/11/2026";
            pay.Cell(2, 7).Value = "হাতে নগদ";
            wb.Save();
        }

        var book = _store.Load();
        var t = Assert.Single(book.Tenants);
        Assert.Equal(10000, t.Rent);
        Assert.Equal(new DateOnly(2026, 11, 1), t.Start);
        var p = Assert.Single(book.Payments);
        Assert.Equal(new YearMonth(2026, 11), p.Month);
        Assert.Equal(PaymentMethod.Cash, p.Method);
        Assert.Equal(8, book.NextReceiptNo());
    }
}
