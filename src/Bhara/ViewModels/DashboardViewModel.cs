using System.Collections.ObjectModel;
using Bhara.Core;
using Bhara.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Bhara.ViewModels;

public sealed record DashboardRow(
    string Id, string Unit, string Name, string Rent, string Paid, string Due,
    RentState State, string StateLabel, string Balance);

/// <summary>ড্যাশবোর্ড: rent status of one month (functional spec §3.1).</summary>
public sealed partial class DashboardViewModel(AppServices services) : PageBase(services)
{
    public override string Section => "dashboard";

    [ObservableProperty] private YearMonth month = YearMonth.Current;
    [ObservableProperty] private string monthLabel = "";
    [ObservableProperty] private string totalRent = "";
    [ObservableProperty] private string totalPaid = "";
    [ObservableProperty] private string totalDue = "";
    [ObservableProperty] private string counts = "";
    [ObservableProperty] private bool isEmpty;
    [ObservableProperty] private bool hasWarnings;

    public ObservableCollection<DashboardRow> Rows { get; } = [];
    public ObservableCollection<string> Warnings { get; } = [];

    protected override void OnLoad()
    {
        var book = Book;
        MonthLabel = Bangla.Month(Month);

        var rows = book.Tenants
            .Where(t => t.Status == TenantStatus.Active ? YearMonth.From(t.Start) <= Month : RentCalculator.IsBillable(t, Month))
            .OrderBy(t => t.Unit, StringComparer.CurrentCulture)
            .ThenBy(t => t.Name, StringComparer.CurrentCulture)
            .Select(t =>
            {
                var paid = RentCalculator.PaidFor(book.Payments, t.Id, Month);
                var state = RentCalculator.State(t.Rent, paid);
                return (t, paid, due: Math.Max(0, t.Rent - paid), state,
                    balance: RentCalculator.Balance(t, book.Payments, Month));
            })
            .ToList();

        Rows.Clear();
        foreach (var r in rows)
            Rows.Add(new DashboardRow(r.t.Id, r.t.Unit, r.t.Name, Bangla.Money(r.t.Rent), Bangla.Money(r.paid),
                Bangla.Money(r.due), r.state, RentCalculator.StateLabel(r.state), RentCalculator.BalanceText(r.balance)));

        TotalRent = Bangla.Money(rows.Sum(r => r.t.Rent));
        TotalPaid = Bangla.Money(rows.Sum(r => r.paid));
        TotalDue = Bangla.Money(rows.Sum(r => r.due));
        Counts = $"{Bangla.ToBanglaDigits(rows.Count(r => r.state == RentState.Paid))} জন পরিশোধিত · " +
                 $"{Bangla.ToBanglaDigits(rows.Count(r => r.state == RentState.Partial))} জন আংশিক · " +
                 $"{Bangla.ToBanglaDigits(rows.Count(r => r.state == RentState.Unpaid))} জন বাকি";
        IsEmpty = book.Tenants.Count == 0;

        Warnings.Clear();
        foreach (var w in book.Warnings) Warnings.Add(w);
        HasWarnings = Warnings.Count > 0;
    }

    partial void OnMonthChanged(YearMonth value)
    {
        if (Main is not null) Load();
    }

    [RelayCommand] private void PrevMonth() => Month = Month.AddMonths(-1);
    [RelayCommand] private void NextMonth() => Month = Month.AddMonths(1);
    [RelayCommand] private void ThisMonth() => Month = YearMonth.Current;

    [RelayCommand] private void Open(DashboardRow? row)
    {
        if (row is not null) Main.Navigate(new TenantDetailViewModel(S, row.Id));
    }

    [RelayCommand] private void Pay(DashboardRow? row)
    {
        if (row is not null) Main.Navigate(new PaymentViewModel(S, row.Id, Month));
    }

    [RelayCommand] private void NewTenant() => Main.Navigate(new TenantEditViewModel(S, null));
}
