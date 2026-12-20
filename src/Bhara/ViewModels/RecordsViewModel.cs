using System.Collections.ObjectModel;
using Bhara.Core;
using Bhara.Core.Models;
using Bhara.Printing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Bhara.ViewModels;

/// <summary>হিসাব: all payments, filtered by month and tenant (functional spec §3.8).</summary>
public sealed partial class RecordsViewModel(AppServices services) : PageBase(services)
{
    private bool _filling;

    public override string Section => "records";

    [ObservableProperty] private IReadOnlyList<Option<YearMonth?>> monthOptions = [];
    [ObservableProperty] private Option<YearMonth?>? selectedMonth;
    [ObservableProperty] private IReadOnlyList<Option<string?>> tenantOptions = [];
    [ObservableProperty] private Option<string?>? selectedTenant;
    [ObservableProperty] private string total = "";
    [ObservableProperty] private string count = "";
    [ObservableProperty] private bool hasRows;

    public ObservableCollection<PaymentRow> Rows { get; } = [];

    protected override void OnLoad()
    {
        var book = Book;
        _filling = true;
        try
        {
            var now = YearMonth.Current;
            var months = book.Payments.Select(p => p.Month).Append(now).Distinct().OrderByDescending(m => m)
                .Select(m => new Option<YearMonth?>(m, Bangla.Month(m)));
            var previousMonth = SelectedMonth;
            MonthOptions = [new Option<YearMonth?>(null, "সব মাস"), .. months];
            SelectedMonth = previousMonth is null
                ? MonthOptions.First(o => o.Value == now)                        // first visit: this month
                : MonthOptions.FirstOrDefault(o => o.Value == previousMonth.Value) ?? MonthOptions[0];

            var tenants = book.Tenants.OrderBy(t => t.Name, StringComparer.CurrentCulture)
                .Select(t => new Option<string?>(t.Id, MainViewModel.TenantLabel(t)));
            var previousTenant = SelectedTenant?.Value;
            TenantOptions = [new Option<string?>(null, "সবাই"), .. tenants];
            SelectedTenant = TenantOptions.FirstOrDefault(o => o.Value == previousTenant) ?? TenantOptions[0];
        }
        finally
        {
            _filling = false;
        }
        Fill(book);
    }

    private void Fill(Book book)
    {
        var month = SelectedMonth?.Value;
        var tenantId = SelectedTenant?.Value;
        var list = book.Payments
            .Where(p => month is null || p.Month == month)
            .Where(p => tenantId is null || p.TenantId.Equals(tenantId, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(p => p.ReceiptNo)
            .ToList();

        Rows.Clear();
        foreach (var p in list) Rows.Add(TenantDetailViewModel.ToRow(p, book.FindTenant(p.TenantId)));
        Total = Bangla.Money(list.Sum(p => p.Amount));
        Count = $"{Bangla.ToBanglaDigits(list.Count)}টি জমা";
        HasRows = list.Count > 0;
    }

    partial void OnSelectedMonthChanged(Option<YearMonth?>? value)
    {
        if (!_filling && Main is not null) Fill(Book);
    }

    partial void OnSelectedTenantChanged(Option<string?>? value)
    {
        if (!_filling && Main is not null) Fill(Book);
    }

    [RelayCommand] private void Receipt(PaymentRow? row)
    {
        if (row is not null) Main.ShowReceipt(row.ReceiptNo);
    }

    [RelayCommand] private void Delete(PaymentRow? row)
    {
        if (row is not null && Main.DeletePayment(row.ReceiptNo)) Load();
    }

    [RelayCommand]
    private void Print()
    {
        var title = $"জমার হিসাব — {SelectedMonth?.Label ?? "সব মাস"}" +
                    (SelectedTenant?.Value is null ? "" : $" — {SelectedTenant.Label}");
        var rows = Rows.ToList();
        var settings = Book.Settings;
        Main.TryRun(() => PrintPreviewWindow.Show(title, _ => RecordsDocument.Build(title, settings, rows, Total, Count)));
    }
}
