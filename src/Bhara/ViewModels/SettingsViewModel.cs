using System.Text.RegularExpressions;
using Bhara.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Bhara.ViewModels;

/// <summary>সেটিংস: landlord details, contract text, file info and full backup (functional spec §3.9, §3.10).</summary>
public sealed partial class SettingsViewModel(AppServices services, bool firstRun = false) : PageBase(services)
{
    private static readonly IReadOnlySet<string> Fields = new HashSet<string>
    {
        nameof(LandlordName), nameof(LandlordPhone), nameof(HouseName), nameof(HouseAddress), nameof(ContractText),
    };

    public override string Section => "settings";
    protected override IReadOnlySet<string> TrackedFields => Fields;

    public bool FirstRun { get; } = firstRun;

    [ObservableProperty] private string landlordName = "";
    [ObservableProperty] private string landlordPhone = "";
    [ObservableProperty] private string houseName = "";
    [ObservableProperty] private string houseAddress = "";
    [ObservableProperty] private string contractText = "";
    [ObservableProperty] private string excelPath = "";
    [ObservableProperty] private string backupInfo = "";
    [ObservableProperty] private string documentsInfo = "";

    public string Placeholders { get; } = string.Join("   ", ContractFiller.Placeholders.Select(p => "{" + p + "}"));

    protected override void OnLoad()
    {
        var book = Book;
        LandlordName = book.Settings.LandlordName;
        LandlordPhone = book.Settings.LandlordPhone;
        HouseName = book.Settings.HouseName;
        HouseAddress = book.Settings.HouseAddress;
        ContractText = string.Join(Environment.NewLine + Environment.NewLine, ContractFiller.Paragraphs(book));
        RefreshInfo();
    }

    private void RefreshInfo()
    {
        ExcelPath = S.Paths.ExcelFile;
        BackupInfo = $"{S.Paths.BackupDir}  ({Bangla.ToBanglaDigits(S.Backup.ExcelBackups().Count)}টি ব্যাকআপ)";
        var mb = S.Documents.TotalBytes() / 1024d / 1024d;
        DocumentsInfo = $"{S.Paths.DocumentsDir}  ({Bangla.ToBanglaDigits(mb.ToString("0.0"))} MB)";
    }

    [RelayCommand]
    private void Save()
    {
        var paragraphs = Regex.Split(ContractText.Replace("\r\n", "\n"), @"\n\s*\n")
            .Select(p => p.Trim())
            .Where(p => p.Length > 0)
            .ToList();
        if (paragraphs.Count == 0)
        {
            Dialogs.Error("চুক্তিপত্রের লেখা খালি রাখা যাবে না।");
            return;
        }

        var ok = Main.TryRun(() => S.Store.Mutate(book =>
        {
            book.Settings.LandlordName = LandlordName.Trim();
            book.Settings.LandlordPhone = LandlordPhone.Trim();
            book.Settings.HouseName = HouseName.Trim();
            book.Settings.HouseAddress = HouseAddress.Trim();
            book.Contract = paragraphs;
        }));
        if (!ok) return;

        IsDirty = false;
        Main.SetStatus("সংরক্ষণ করা হয়েছে।");
        if (FirstRun) Main.ResetTo(new DashboardViewModel(S));
        else Load();
    }

    [RelayCommand]
    private void ResetContract()
    {
        if (!Dialogs.Confirm("চুক্তিপত্রের লেখা নমুনা লেখায় ফিরিয়ে আনবেন? (\"সংরক্ষণ\" চাপলে তবেই বদলাবে)")) return;
        ContractText = string.Join(Environment.NewLine + Environment.NewLine, ContractFiller.DefaultParagraphs);
    }

    [RelayCommand] private void OpenFolder() => Dialogs.OpenInShell(S.Paths.Root);

    [RelayCommand]
    private void OpenBackupFolder()
    {
        Directory.CreateDirectory(S.Paths.BackupDir);
        Dialogs.OpenInShell(S.Paths.BackupDir);
    }
}
