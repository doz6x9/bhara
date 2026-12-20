using System.Collections.ObjectModel;
using System.Windows.Media;
using Bhara.Core;
using Bhara.Core.Documents;
using Bhara.Core.Models;
using Bhara.Printing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;

namespace Bhara.ViewModels;

public sealed record InfoItem(string Label, string Value);

public sealed record PaymentRow(int ReceiptNo, string Receipt, string Month, string Amount, string Date, string Method, string Note, string TenantName, string Unit);

/// <summary>A document card with a thumbnail that is loaded in the background.</summary>
public sealed partial class DocumentCard(TenantDocument doc) : ObservableObject
{
    public TenantDocument Doc { get; } = doc;
    public string TypeLabel => Doc.TypeLabel;
    public string Added => Bangla.Date(DateOnly.FromDateTime(Doc.Added));
    public bool IsPdf => Doc.IsPdf;

    [ObservableProperty] private ImageSource? thumbnail;
}

/// <summary>ভাড়াটিয়ার বিবরণ (functional spec §3.3, §3.11).</summary>
public sealed partial class TenantDetailViewModel(AppServices services, string tenantId) : PageBase(services)
{
    private Tenant? _tenant;

    public override string Section => "tenants";
    public override string Title => Name;
    public string TenantId { get; } = tenantId;

    [ObservableProperty] private string name = "";
    [ObservableProperty] private string subtitle = "";
    [ObservableProperty] private string statusLabel = "";
    [ObservableProperty] private bool isActive;
    [ObservableProperty] private string totalPaid = "";
    [ObservableProperty] private string balance = "";
    [ObservableProperty] private bool hasPayments;
    [ObservableProperty] private bool hasDocuments;
    [ObservableProperty] private Avatar? tenantAvatar;

    public ObservableCollection<InfoItem> Info { get; } = [];
    public ObservableCollection<PaymentRow> Payments { get; } = [];
    public ObservableCollection<DocumentCard> Documents { get; } = [];

    protected override void OnLoad()
    {
        var book = Book;
        _tenant = book.FindTenant(TenantId) ?? throw new BharaException($"ভাড়াটিয়া \"{TenantId}\" খুঁজে পাওয়া যায়নি। এক্সেল ফাইল থেকে হয়তো মুছে ফেলা হয়েছে।");
        var t = _tenant;

        Name = t.Name;
        TenantAvatar = Avatar.For(t.Id, t.Name);
        Subtitle = $"আইডি: {t.Id}" + (t.Unit.Length > 0 ? $"  ·  ফ্ল্যাট: {t.Unit}" : "");
        StatusLabel = Labels.Status(t.Status) + (t.Status == TenantStatus.MovedOut && t.MovedOut is { } mo ? $" ({Bangla.Date(mo)})" : "");
        IsActive = t.Status == TenantStatus.Active;

        Info.Clear();
        void Add(string label, string value) => Info.Add(new InfoItem(label, string.IsNullOrWhiteSpace(value) ? "—" : value));
        Add("পিতার নাম", t.FatherName);
        Add("মাতার নাম", t.MotherName);
        Add("ফোন", t.Phone);
        Add("ইমেইল", t.Email);
        Add("এনআইডি নম্বর", t.Nid);
        Add("ফ্ল্যাট/ইউনিট", t.Unit);
        Add("মাসিক ভাড়া", Bangla.Money(t.Rent));
        Add("জামানত", t.Deposit > 0 ? Bangla.Money(t.Deposit) : "");
        Add("শুরুর তারিখ", Bangla.Date(t.Start));
        Add("স্থায়ী ঠিকানা", t.Address);
        Add("নোট", t.Note);

        TotalPaid = Bangla.Money(RentCalculator.TotalPaid(book.Payments, t.Id));
        Balance = RentCalculator.BalanceText(RentCalculator.Balance(t, book.Payments, YearMonth.Current));

        Payments.Clear();
        foreach (var p in book.Payments.Where(p => p.TenantId.Equals(t.Id, StringComparison.OrdinalIgnoreCase)).OrderByDescending(p => p.ReceiptNo))
            Payments.Add(ToRow(p, t));
        HasPayments = Payments.Count > 0;

        LoadDocuments();
    }

    internal static PaymentRow ToRow(Payment p, Tenant? t) =>
        new(p.ReceiptNo, Bangla.ReceiptNo(p.ReceiptNo), Bangla.Month(p.Month), Bangla.Money(p.Amount),
            Bangla.Date(p.PaidOn), Labels.Method(p.Method), p.Note, p.TenantName, t?.Unit ?? "");

    private void LoadDocuments()
    {
        Documents.Clear();
        foreach (var d in S.Documents.List(TenantId))
        {
            var card = new DocumentCard(d);
            Documents.Add(card);
            _ = LoadThumbnailAsync(card);
        }
        HasDocuments = Documents.Count > 0;
    }

    private static async Task LoadThumbnailAsync(DocumentCard card)
    {
        try
        {
            card.Thumbnail = await ImageLoader.ThumbnailAsync(card.Doc.FilePath, 240);
        }
        catch (Exception ex)
        {
            Log.Warn($"Thumbnail failed for {card.Doc.FilePath}: {ex.Message}");
        }
    }

    // ---------------- Actions ----------------

    [RelayCommand] private void Pay() => Main.Navigate(new PaymentViewModel(S, TenantId, null));

    [RelayCommand] private void Edit() => Main.Navigate(new TenantEditViewModel(S, TenantId));

    [RelayCommand]
    private void MoveOut()
    {
        if (!Dialogs.Confirm($"{Name}-কে আজকের তারিখে \"চলে গেছেন\" হিসেবে চিহ্নিত করবেন?\nতারিখ পরে \"সম্পাদনা\" থেকে বদলানো যাবে। পুরনো হিসাব থেকে যাবে।"))
            return;
        if (Main.TryRun(() => S.Store.Mutate(b =>
            {
                var t = b.FindTenant(TenantId) ?? throw new BharaException("ভাড়াটিয়া খুঁজে পাওয়া যায়নি।");
                t.Status = TenantStatus.MovedOut;
                t.MovedOut ??= DateOnly.FromDateTime(DateTime.Today);
            })))
        {
            Main.SetStatus($"{Name}: চলে গেছেন হিসেবে চিহ্নিত করা হয়েছে।");
            Load();
        }
    }

    [RelayCommand]
    private void Reactivate()
    {
        if (Main.TryRun(() => S.Store.Mutate(b =>
            {
                var t = b.FindTenant(TenantId) ?? throw new BharaException("ভাড়াটিয়া খুঁজে পাওয়া যায়নি।");
                t.Status = TenantStatus.Active;
                t.MovedOut = null;
            })))
        {
            Main.SetStatus($"{Name}: আবার সক্রিয় করা হয়েছে।");
            Load();
        }
    }

    [RelayCommand] private void Receipt(PaymentRow? row)
    {
        if (row is not null) Main.ShowReceipt(row.ReceiptNo);
    }

    [RelayCommand] private void DeletePayment(PaymentRow? row)
    {
        if (row is not null && Main.DeletePayment(row.ReceiptNo)) Load();
    }

    [RelayCommand]
    private async Task Contract()
    {
        if (_tenant is null) return;
        var tenant = _tenant;
        var book = Book;

        // NID front and back, if uploaded, for the optional last page.
        var nidImages = new List<ImageSource>();
        foreach (var d in S.Documents.List(TenantId).Where(d => d.Type is DocumentType.NidFront or DocumentType.NidBack).OrderBy(d => d.Type))
        {
            try { nidImages.Add(await ImageLoader.FirstPageAsync(d.FilePath)); }
            catch (Exception ex) { Log.Warn($"NID image failed: {ex.Message}"); }
        }

        Main.TryRun(() => PrintPreviewWindow.Show(
            $"চুক্তিপত্র — {tenant.Name}",
            attach => ContractDocument.Build(tenant, book.Settings, ContractFiller.Paragraphs(book), attach ? nidImages : null),
            nidImages.Count > 0 ? "এনআইডির কপি সংযুক্ত করুন" : null));
    }

    // ---------------- Documents ----------------

    [RelayCommand]
    private void Upload()
    {
        var dialog = new OpenFileDialog
        {
            Title = "কাগজপত্র বেছে নিন",
            Filter = "ছবি বা PDF (*.jpg;*.jpeg;*.png;*.pdf)|*.jpg;*.jpeg;*.png;*.pdf",
            Multiselect = true,
        };
        if (dialog.ShowDialog() == true) AddDocuments(dialog.FileNames);
    }

    /// <summary>Called by the view when files are dragged onto the documents panel.</summary>
    public void DropFiles(string[] files) => AddDocuments(files);

    private void AddDocuments(IReadOnlyList<string> files)
    {
        if (files.Count == 0 || _tenant is null) return;
        var type = DocumentTypeDialog.Pick(files.Count);
        if (type is null) return;

        var problems = new List<string>();
        var added = 0;
        foreach (var f in files)
        {
            try
            {
                S.Documents.Add(_tenant.Id, _tenant.Name, f, type.Value);
                added++;
            }
            catch (DocumentException ex)
            {
                problems.Add($"{Path.GetFileName(f)}: {ex.Message}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Error($"Copy failed: {f}", ex);
                problems.Add($"{Path.GetFileName(f)}: ফাইলটি কপি করা যায়নি।");
            }
        }

        LoadDocuments();
        if (added > 0) Main.SetStatus($"{Bangla.ToBanglaDigits(added)}টি কাগজ যোগ করা হয়েছে।");
        if (problems.Count > 0) Dialogs.Error("কিছু ফাইল যোগ করা যায়নি:\n\n" + string.Join("\n", problems));
    }

    [RelayCommand]
    private void OpenFolder()
    {
        if (_tenant is null) return;
        Main.TryRun(() => Dialogs.OpenInShell(S.Documents.EnsureFolder(_tenant.Id, _tenant.Name)));
    }

    [RelayCommand] private void ViewDocument(DocumentCard? card)
    {
        if (card is not null) Dialogs.OpenInShell(card.Doc.FilePath);
    }

    [RelayCommand]
    private async Task PrintDocument(DocumentCard? card)
    {
        if (card is null) return;
        try
        {
            var doc = await DocumentPrint.BuildAsync(card.Doc.FilePath);
            PrintPreviewWindow.Show($"{card.TypeLabel} — {Name}", _ => doc);
        }
        catch (Exception ex)
        {
            Log.Error($"Print document failed: {card.Doc.FilePath}", ex);
            Dialogs.Error("ফাইলটি প্রিন্টের জন্য খোলা গেল না।");
        }
    }

    [RelayCommand]
    private void DeleteDocument(DocumentCard? card)
    {
        if (card is null) return;
        if (!Dialogs.Confirm($"এই কাগজটি ({card.TypeLabel}) মুছে ফেলবেন?\nএটি \"{DocumentStore.RecycleFolderName}\" ফোল্ডারে সরানো হবে।")) return;
        if (Main.TryRun(() => S.Documents.Recycle(card.Doc, TenantId)))
        {
            LoadDocuments();
            Main.SetStatus("কাগজটি মুছে ফেলা হয়েছে।");
        }
    }
}
