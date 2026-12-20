using System.Collections.ObjectModel;
using System.Windows.Media;
using Bhara.Core;
using Bhara.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Bhara.ViewModels;

public sealed record DashboardRow(
    string Id, string Unit, string Name, string Sub, string Rent, string Paid, string Due,
    RentState State, string StateLabel, string Balance, string Initial, Brush AvatarBg, Brush AvatarFg);

/// <summary>One bar of the "monthly collection" chart.</summary>
public sealed record ChartBar(YearMonth Month, string Label, double Height, string Value, bool IsSelected);

public sealed record RecentPayment(int ReceiptNo, string Name, string Detail, string Amount, string Initial, Brush AvatarBg, Brush AvatarFg);

/// <summary>ড্যাশবোর্ড: rent status of one month (functional spec §3.1).</summary>
public sealed partial class DashboardViewModel(AppServices services) : PageBase(services)
{
    private const double ChartHeight = 150;

    private static readonly string[] ShortMonths =
        ["জানু", "ফেব্রু", "মার্চ", "এপ্রি", "মে", "জুন", "জুলা", "আগ", "সেপ্টে", "অক্টো", "নভে", "ডিসে"];

    public override string Section => "dashboard";

    [ObservableProperty] private YearMonth month = YearMonth.Current;
    [ObservableProperty] private string monthLabel = "";
    [ObservableProperty] private string greeting = "";
    [ObservableProperty] private string totalRent = "";
    [ObservableProperty] private string totalPaid = "";
    [ObservableProperty] private string totalDue = "";
    [ObservableProperty] private string tenantCount = "";
    [ObservableProperty] private string counts = "";
    [ObservableProperty] private string collectedPercent = "";
    [ObservableProperty] private string dueHeadline = "";
    [ObservableProperty] private string dueDetail = "";
    [ObservableProperty] private bool hasDue;
    [ObservableProperty] private bool isEmpty;
    [ObservableProperty] private bool hasWarnings;
    [ObservableProperty] private bool hasRecent;
    [ObservableProperty] private string chartTotal = "";

    public ObservableCollection<DashboardRow> Rows { get; } = [];
    public ObservableCollection<ChartBar> Chart { get; } = [];
    public ObservableCollection<RecentPayment> Recent { get; } = [];
    public ObservableCollection<string> Warnings { get; } = [];

    protected override void OnLoad()
    {
        var book = Book;
        MonthLabel = Bangla.Month(Month);
        var landlord = book.Settings.LandlordName;
        var today = DateTime.Today;
        var todayText = $"আজ {Bangla.ToBanglaDigits(today.Day)} {Bangla.MonthName(today.Month)} {Bangla.ToBanglaDigits(today.Year)}";
        Greeting = (string.IsNullOrWhiteSpace(landlord) ? "স্বাগতম!" : $"স্বাগতম, {landlord}!") + "  ·  " + todayText;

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
        {
            var avatar = Avatar.For(r.t.Id, r.t.Name);
            var sub = (r.t.Unit.Length > 0 ? $"ফ্ল্যাট {r.t.Unit} · " : "") + $"{Bangla.Money(r.t.Rent)}/মাস";
            Rows.Add(new DashboardRow(r.t.Id, r.t.Unit, r.t.Name, sub, Bangla.Money(r.t.Rent), Bangla.Money(r.paid),
                Bangla.Money(r.due), r.state, RentCalculator.StateLabel(r.state), RentCalculator.BalanceText(r.balance),
                avatar.Initial, avatar.AvatarBg, avatar.AvatarFg));
        }

        var rentSum = rows.Sum(r => r.t.Rent);
        var paidSum = rows.Sum(r => r.paid);
        var dueSum = rows.Sum(r => r.due);
        TotalRent = Bangla.Money(rentSum);
        TotalPaid = Bangla.Money(paidSum);
        TotalDue = Bangla.Money(dueSum);
        CollectedPercent = rentSum > 0 ? $"মোট ভাড়ার {Bangla.ToBanglaDigits(Math.Min(100, paidSum * 100 / rentSum))}% আদায়" : "এই মাসে কোনো ভাড়া নেই";
        TenantCount = $"{Bangla.ToBanglaDigits(rows.Count)} জন";
        Counts = $"{Bangla.ToBanglaDigits(rows.Count(r => r.state == RentState.Paid))} পরিশোধিত · " +
                 $"{Bangla.ToBanglaDigits(rows.Count(r => r.state == RentState.Partial))} আংশিক · " +
                 $"{Bangla.ToBanglaDigits(rows.Count(r => r.state == RentState.Unpaid))} বাকি";

        var owing = rows.Where(r => r.due > 0).ToList();
        HasDue = owing.Count > 0;
        DueHeadline = HasDue ? "ভাড়া বাকি আছে।" : "সবার ভাড়া পরিশোধিত।";
        DueDetail = HasDue
            ? $"{MonthLabel}-এ {Bangla.ToBanglaDigits(owing.Count)} জনের কাছে মোট {Bangla.Money(dueSum)} পাওনা।"
            : $"{MonthLabel}-এর সব ভাড়া আদায় হয়েছে।";
        IsEmpty = book.Tenants.Count == 0;

        BuildChart(book);
        BuildRecent(book);

        Warnings.Clear();
        foreach (var w in book.Warnings) Warnings.Add(w);
        HasWarnings = Warnings.Count > 0;
    }

    /// <summary>Money collected for each of the 12 months ending with the selected month.</summary>
    private void BuildChart(Book book)
    {
        var months = Enumerable.Range(0, 12).Select(i => Month.AddMonths(i - 11)).ToList();
        var totals = months.Select(m => book.Payments.Where(p => p.Month == m).Sum(p => p.Amount)).ToList();
        var max = Math.Max(1, totals.Max());

        Chart.Clear();
        for (var i = 0; i < months.Count; i++)
        {
            var m = months[i];
            var height = totals[i] == 0 ? 4 : Math.Max(8, totals[i] / (double)max * ChartHeight);
            var label = ShortMonths[m.Month - 1] + (m.Month == 1 || i == 0 ? $" {Bangla.ToBanglaDigits(m.Year % 100)}" : "");
            Chart.Add(new ChartBar(m, label, height, Bangla.Money(totals[i]), m == Month));
        }
        ChartTotal = $"গত ১২ মাসে মোট আদায় {Bangla.Money(totals.Sum())}";
    }

    private void BuildRecent(Book book)
    {
        Recent.Clear();
        foreach (var p in book.Payments.OrderByDescending(p => p.ReceiptNo).Take(5))
        {
            var avatar = Avatar.For(p.TenantId, p.TenantName);
            Recent.Add(new RecentPayment(p.ReceiptNo, p.TenantName,
                $"{Bangla.Month(p.Month)} · {Bangla.Date(p.PaidOn)}", Bangla.Money(p.Amount),
                avatar.Initial, avatar.AvatarBg, avatar.AvatarFg));
        }
        HasRecent = Recent.Count > 0;
    }

    partial void OnMonthChanged(YearMonth value)
    {
        if (Main is not null) Load();
    }

    [RelayCommand] private void PrevMonth() => Month = Month.AddMonths(-1);
    [RelayCommand] private void NextMonth() => Month = Month.AddMonths(1);
    [RelayCommand] private void ThisMonth() => Month = YearMonth.Current;

    [RelayCommand] private void SelectBar(ChartBar? bar)
    {
        if (bar is not null) Month = bar.Month;
    }

    [RelayCommand] private void Open(DashboardRow? row)
    {
        if (row is not null) Main.Navigate(new TenantDetailViewModel(S, row.Id));
    }

    [RelayCommand] private void Pay(DashboardRow? row)
    {
        if (row is not null) Main.Navigate(new PaymentViewModel(S, row.Id, Month));
    }

    [RelayCommand] private void Receipt(RecentPayment? p)
    {
        if (p is not null) Main.ShowReceipt(p.ReceiptNo);
    }

    [RelayCommand] private void NewTenant() => Main.Navigate(new TenantEditViewModel(S, null));

    [RelayCommand] private void ShowRecords() => Main.ResetTo(new RecordsViewModel(S));
}
