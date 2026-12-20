using System.Collections.ObjectModel;
using Bhara.Core;
using Bhara.Core.Documents;
using Bhara.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;

namespace Bhara.ViewModels;

public sealed record PendingDocument(string Path, DocumentType Type)
{
    public string FileName => System.IO.Path.GetFileName(Path);
    public string TypeLabel => DocumentTypes.Label(Type);
}

/// <summary>নতুন ভাড়াটিয়া / তথ্য সম্পাদনা (functional spec §3.4, §4.1).</summary>
public sealed partial class TenantEditViewModel(AppServices services, string? tenantId) : PageBase(services)
{
    private static readonly IReadOnlySet<string> Fields = new HashSet<string>
    {
        nameof(Name), nameof(FatherName), nameof(MotherName), nameof(Phone), nameof(Email), nameof(Nid), nameof(Unit),
        nameof(RentText), nameof(DepositText), nameof(StartDate), nameof(MovedOutDate), nameof(Address), nameof(Note),
    };

    public override string Section => "tenants";
    public override string Title => IsNew ? "নতুন ভাড়াটিয়া" : $"{Name} — সম্পাদনা";
    protected override IReadOnlySet<string> TrackedFields => Fields;

    public bool IsNew => tenantId is null;
    public string Heading => IsNew ? "নতুন ভাড়াটিয়া" : "তথ্য সম্পাদনা";

    [ObservableProperty] private string name = "";
    [ObservableProperty] private string fatherName = "";
    [ObservableProperty] private string motherName = "";
    [ObservableProperty] private string phone = "";
    [ObservableProperty] private string email = "";
    [ObservableProperty] private string nid = "";
    [ObservableProperty] private string unit = "";
    [ObservableProperty] private string rentText = "";
    [ObservableProperty] private string depositText = "";
    [ObservableProperty] private DateTime? startDate = DateTime.Today;
    [ObservableProperty] private DateTime? movedOutDate;
    [ObservableProperty] private string address = "";
    [ObservableProperty] private string note = "";
    [ObservableProperty] private bool isMovedOut;

    [ObservableProperty] private string nameError = "";
    [ObservableProperty] private string rentError = "";
    [ObservableProperty] private string depositError = "";
    [ObservableProperty] private string startError = "";
    [ObservableProperty] private string emailError = "";
    [ObservableProperty] private string movedOutError = "";

    public ObservableCollection<PendingDocument> PendingDocuments { get; } = [];

    protected override void OnLoad()
    {
        if (tenantId is null) return;
        var t = Book.FindTenant(tenantId) ?? throw new BharaException($"ভাড়াটিয়া \"{tenantId}\" খুঁজে পাওয়া যায়নি।");
        Name = t.Name;
        FatherName = t.FatherName;
        MotherName = t.MotherName;
        Phone = t.Phone;
        Email = t.Email;
        Nid = t.Nid;
        Unit = t.Unit;
        RentText = t.Rent.ToString();
        DepositText = t.Deposit > 0 ? t.Deposit.ToString() : "";
        StartDate = t.Start.ToDateTime(TimeOnly.MinValue);
        IsMovedOut = t.Status == TenantStatus.MovedOut;
        MovedOutDate = t.MovedOut?.ToDateTime(TimeOnly.MinValue);
        Address = t.Address;
        Note = t.Note;
    }

    private bool Validate(out long rent, out long deposit)
    {
        NameError = Name.Trim().Length == 0 ? "\"নাম\" পূরণ করুন" : "";

        rent = 0;
        RentError = RentText.Trim().Length == 0 ? "\"মাসিক ভাড়া\" পূরণ করুন"
            : !Bangla.TryParseNumber(RentText, out rent) || rent < 0 ? "সঠিক টাকার পরিমাণ লিখুন" : "";

        deposit = 0;
        DepositError = DepositText.Trim().Length > 0 && (!Bangla.TryParseNumber(DepositText, out deposit) || deposit < 0)
            ? "সঠিক টাকার পরিমাণ লিখুন" : "";

        StartError = StartDate is null ? "\"শুরুর তারিখ\" পূরণ করুন" : "";
        EmailError = Email.Trim().Length > 0 && !Bangla.IsValidEmail(Email) ? "সঠিক ইমেইল ঠিকানা লিখুন" : "";
        MovedOutError = IsMovedOut && MovedOutDate is { } mo && StartDate is { } st && mo < st
            ? "চলে যাওয়ার তারিখ শুরুর তারিখের আগে হতে পারে না" : "";

        return NameError.Length + RentError.Length + DepositError.Length + StartError.Length + EmailError.Length + MovedOutError.Length == 0;
    }

    [RelayCommand]
    private void Save()
    {
        if (!Validate(out var rent, out var deposit))
        {
            Dialogs.Error("কিছু ঘর ঠিক নেই। লাল লেখাগুলো দেখুন।");
            return;
        }

        string? savedId = null;
        string? oldName = null;
        var ok = Main.TryRun(() => savedId = S.Store.Mutate(book =>
        {
            Tenant t;
            if (tenantId is null)
            {
                t = book.AddTenant(new Tenant());
            }
            else
            {
                t = book.FindTenant(tenantId) ?? throw new BharaException("ভাড়াটিয়া খুঁজে পাওয়া যায়নি।");
                oldName = t.Name;
            }

            t.Name = Name.Trim();
            t.FatherName = FatherName.Trim();
            t.MotherName = MotherName.Trim();
            t.Phone = Phone.Trim();
            t.Email = Email.Trim();
            t.Nid = Nid.Trim();
            t.Unit = Unit.Trim();
            t.Rent = rent;
            t.Deposit = deposit;
            t.Start = DateOnly.FromDateTime(StartDate!.Value);
            t.Address = Address.Trim();
            t.Note = Note.Trim();
            if (t.Status == TenantStatus.MovedOut)
                t.MovedOut = MovedOutDate is { } mo ? DateOnly.FromDateTime(mo) : t.MovedOut;

            // Keep the name copied into the payments sheet up to date.
            if (oldName is not null && oldName != t.Name)
                foreach (var p in book.Payments.Where(p => p.TenantId.Equals(t.Id, StringComparison.OrdinalIgnoreCase)))
                    p.TenantName = t.Name;

            return t.Id;
        }));
        if (!ok || savedId is null) return;

        // Documents: rename the folder after a name change; copy files picked on the "new" form.
        S.Documents.SyncFolderName(savedId, Name.Trim());
        var problems = new List<string>();
        foreach (var d in PendingDocuments)
        {
            try { S.Documents.Add(savedId, Name.Trim(), d.Path, d.Type); }
            catch (Exception ex) when (ex is DocumentException or IOException or UnauthorizedAccessException)
            {
                problems.Add($"{d.FileName}: {(ex is DocumentException ? ex.Message : "ফাইলটি কপি করা যায়নি।")}");
            }
        }
        if (problems.Count > 0) Dialogs.Error("কিছু ফাইল যোগ করা যায়নি:\n\n" + string.Join("\n", problems));

        IsDirty = false;
        Main.SetStatus($"সংরক্ষণ করা হয়েছে: {Name.Trim()} ({savedId})");
        if (IsNew) Main.Replace(new TenantDetailViewModel(S, savedId));
        else Main.BackAfterSave();
    }

    [RelayCommand]
    private void Cancel() => Main.Back();

    [RelayCommand]
    private void AddDocuments()
    {
        var dialog = new OpenFileDialog
        {
            Title = "কাগজপত্র বেছে নিন",
            Filter = "ছবি বা PDF (*.jpg;*.jpeg;*.png;*.pdf)|*.jpg;*.jpeg;*.png;*.pdf",
            Multiselect = true,
        };
        if (dialog.ShowDialog() != true) return;
        var type = DocumentTypeDialog.Pick(dialog.FileNames.Length);
        if (type is null) return;

        var problems = new List<string>();
        foreach (var f in dialog.FileNames)
        {
            try
            {
                DocumentStore.Validate(f);
                PendingDocuments.Add(new PendingDocument(f, type.Value));
            }
            catch (DocumentException ex)
            {
                problems.Add($"{Path.GetFileName(f)}: {ex.Message}");
            }
        }
        if (problems.Count > 0) Dialogs.Error(string.Join("\n", problems));
        if (PendingDocuments.Count > 0) IsDirty = true;
    }

    [RelayCommand]
    private void RemovePending(PendingDocument? doc)
    {
        if (doc is not null) PendingDocuments.Remove(doc);
    }
}
