using Bhara.Core;
using Bhara.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Bhara.ViewModels;

/// <summary>টাকা জমা: record a payment (functional spec §3.5).</summary>
public sealed partial class PaymentViewModel(AppServices services, string tenantId, YearMonth? month) : PageBase(services)
{
    private static readonly IReadOnlySet<string> Fields = new HashSet<string>
    {
        nameof(AmountText), nameof(PaidOn), nameof(Note), nameof(SelectedMethod),
    };

    private Tenant? _tenant;
    private bool _userTypedAmount;

    public override string Section => "dashboard";
    public override string Title => "টাকা জমা";
    protected override IReadOnlySet<string> TrackedFields => Fields;

    [ObservableProperty] private string tenantLabel = "";
    [ObservableProperty] private string rentLabel = "";
    [ObservableProperty] private IReadOnlyList<Option<YearMonth>> months = [];
    [ObservableProperty] private Option<YearMonth>? selectedMonth;
    [ObservableProperty] private string amountText = "";
    [ObservableProperty] private DateTime? paidOn = DateTime.Today;
    [ObservableProperty] private Option<PaymentMethod>? selectedMethod;
    [ObservableProperty] private string note = "";
    [ObservableProperty] private string amountWords = "";
    [ObservableProperty] private string amountError = "";
    [ObservableProperty] private string dateError = "";

    public IReadOnlyList<Option<PaymentMethod>> Methods { get; } =
        Labels.Methods.Select(m => new Option<PaymentMethod>(m.Method, m.Label)).ToList();

    protected override void OnLoad()
    {
        var book = Book;
        _tenant = book.FindTenant(tenantId) ?? throw new BharaException($"ভাড়াটিয়া \"{tenantId}\" খুঁজে পাওয়া যায়নি।");
        var t = _tenant;
        TenantLabel = MainViewModel.TenantLabel(t);
        RentLabel = $"মাসিক ভাড়া: {Bangla.Money(t.Rent)}";

        // Months from the start month to a year ahead, each with what is still due.
        var now = YearMonth.Current;
        var start = YearMonth.From(t.Start);
        var first = YearMonth.Min(start, now);
        var last = YearMonth.Max(now, start).AddMonths(12);
        var list = new List<Option<YearMonth>>();
        for (var m = last; m >= first; m = m.AddMonths(-1))
        {
            var due = RentCalculator.DueFor(t, book.Payments, m);
            var label = Bangla.Month(m) + (RentCalculator.IsBillable(t, m) ? (due > 0 ? $"  —  বাকি {Bangla.Money(due)}" : "  —  পরিশোধিত") : "");
            list.Add(new Option<YearMonth>(m, label));
        }
        Months = list;

        var suggested = month ?? RentCalculator.SuggestMonth(t, book.Payments, now);
        SelectedMonth = list.FirstOrDefault(o => o.Value == suggested) ?? list.FirstOrDefault(o => o.Value == now);
        SelectedMethod ??= Methods[0];
        _userTypedAmount = false;
        SuggestAmount();
    }

    partial void OnSelectedMonthChanged(Option<YearMonth>? value)
    {
        if (!_userTypedAmount) SuggestAmount();
    }

    partial void OnAmountTextChanged(string value)
    {
        AmountWords = Bangla.TryParseNumber(value, out var n) && n > 0 ? $"কথায়: {Bangla.Words(n)} টাকা মাত্র" : "";
    }

    /// <summary>Pre-fills what is still due for the selected month.</summary>
    private void SuggestAmount()
    {
        if (_tenant is null || SelectedMonth is null) return;
        var due = RentCalculator.DueFor(_tenant, Book.Payments, SelectedMonth.Value);
        var before = IsDirty;
        AmountText = due > 0 ? due.ToString() : "";
        IsDirty = before;
    }

    /// <summary>Called by the view when the landlord types in the amount box.</summary>
    public void MarkAmountTyped() => _userTypedAmount = true;

    [RelayCommand]
    private void Save()
    {
        AmountError = !Bangla.TryParseNumber(AmountText, out var amount) || amount <= 0 ? "সঠিক টাকার পরিমাণ লিখুন" : "";
        DateError = PaidOn is null ? "\"জমার তারিখ\" পূরণ করুন" : "";
        if (SelectedMonth is null || AmountError.Length > 0 || DateError.Length > 0) return;
        if (Note.Length > 200) Note = Note[..200];

        Payment? saved = null;
        var ok = Main.TryRun(() => saved = S.Store.Mutate(book =>
        {
            var t = book.FindTenant(tenantId) ?? throw new BharaException("ভাড়াটিয়া খুঁজে পাওয়া যায়নি।");
            return book.AddPayment(new Payment
            {
                TenantId = t.Id,
                TenantName = t.Name,
                Month = SelectedMonth.Value,
                Amount = amount,
                PaidOn = DateOnly.FromDateTime(PaidOn!.Value),
                Method = SelectedMethod?.Value ?? PaymentMethod.Cash,
                Note = Note.Trim(),
            });
        }));
        if (!ok || saved is null) return;

        IsDirty = false;
        Main.SetStatus($"সংরক্ষণ করা হয়েছে: রসিদ নং {Bangla.ReceiptNo(saved.ReceiptNo)}, {Bangla.Money(saved.Amount)}");
        Main.BackAfterSave();
        Main.ShowReceipt(saved.ReceiptNo);
    }

    [RelayCommand]
    private void Cancel() => Main.Back();
}
