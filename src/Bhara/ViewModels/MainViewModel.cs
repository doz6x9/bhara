using System.IO;
using System.Windows;
using System.Windows.Threading;
using Bhara.Core;
using Bhara.Core.Models;
using Bhara.Printing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Bhara.ViewModels;

/// <summary>The main window: navigation, status bar, file watching and actions shared by several screens.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly Stack<PageBase> _history = new();
    private FileSystemWatcher? _watcher;
    private DispatcherTimer? _debounce;

    [ObservableProperty] private PageBase? currentPage;
    [ObservableProperty] private string section = "dashboard";
    [ObservableProperty] private string status = "";
    [ObservableProperty] private string windowTitle = "ভাড়ার হিসাব";
    [ObservableProperty] private string houseName = "";
    [ObservableProperty] private string fileInfo = "";
    [ObservableProperty] private string globalSearch = "";
    [ObservableProperty] private string landlordName = "";
    [ObservableProperty] private Avatar landlordAvatar = Avatar.For("landlord", "?");
    [ObservableProperty] private bool isBackingUp;
    [ObservableProperty] private string breadcrumb = "";
    [ObservableProperty] private string sectionIcon = "";

    private static string SectionLabel(string section) => section switch
    {
        "dashboard" => "ড্যাশবোর্ড",
        "tenants" => "ভাড়াটিয়া",
        "records" => "হিসাব",
        "settings" => "সেটিংস",
        _ => "ভাড়ার হিসাব",
    };

    private static string SectionGlyph(string section) => section switch
    {
        "tenants" => "",
        "records" => "",
        "settings" => "",
        _ => "",
    };

    private void UpdateBreadcrumb()
    {
        var label = SectionLabel(Section);
        var title = CurrentPage?.Title ?? "";
        Breadcrumb = title.Length == 0 || title == label ? $"{label}  ›" : $"{label}  ›  {title}";
        SectionIcon = SectionGlyph(Section);
    }

    /// <summary>Windows switched light/dark: rebuild the current screen so badges and avatars pick up the new colours.</summary>
    public void OnThemeChanged()
    {
        UpdateHeader();
        if (CurrentPage is { IsDirty: false } page && page is not ErrorViewModel) Show(page);
    }

    public MainViewModel(AppServices services)
    {
        S = services;
        FileInfo = S.Paths.ExcelFile;
    }

    /// <summary>"২০ ডিসেম্বর ২০২৬" in the top bar.</summary>
    public string TodayText
    {
        get
        {
            var d = DateTime.Today;
            return $"{Bangla.ToBanglaDigits(d.Day)} {Bangla.MonthName(d.Month)} {Bangla.ToBanglaDigits(d.Year)}";
        }
    }

    /// <summary>Raised by Ctrl+F; the window moves the keyboard focus to the search box.</summary>
    public event Action? FocusSearchRequested;

    [RelayCommand] private void FocusSearch() => FocusSearchRequested?.Invoke();

    /// <summary>Enter in the top search box: show matching tenants.</summary>
    [RelayCommand]
    private void Search()
    {
        var text = GlobalSearch.Trim();
        ResetTo(new TenantListViewModel(S, text, includeMovedOut: text.Length > 0));
    }

    /// <summary>The full backup .zip (Excel file + all documents), from the sidebar card or Settings.</summary>
    [RelayCommand]
    public async Task FullBackup()
    {
        if (IsBackingUp) return;
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "সম্পূর্ণ ব্যাকআপ কোথায় রাখবেন?",
            Filter = "ZIP ফাইল (*.zip)|*.zip",
            FileName = Path.GetFileName(S.Backup.DefaultFullBackupPath()),
            InitialDirectory = Directory.CreateDirectory(S.Paths.BackupDir).FullName,
        };
        if (dialog.ShowDialog() != true) return;

        IsBackingUp = true;
        SetStatus("ব্যাকআপ তৈরি হচ্ছে…");
        try
        {
            var target = dialog.FileName;
            var path = await Task.Run(() => S.Backup.CreateFullBackup(S.Paths.ExcelFile, S.Paths.DocumentsDir, target));
            var mb = new FileInfo(path).Length / 1024d / 1024d;
            SetStatus("সম্পূর্ণ ব্যাকআপ তৈরি হয়েছে।");
            if (Dialogs.Confirm($"সম্পূর্ণ ব্যাকআপ তৈরি হয়েছে:\n{path}\n({Bangla.ToBanglaDigits(mb.ToString("0.0"))} MB)\n\nফোল্ডারটি খুলবেন?"))
                Dialogs.OpenInShell(Path.GetDirectoryName(path)!);
        }
        catch (Exception ex)
        {
            Log.Error("Full backup failed", ex);
            Dialogs.Error("ব্যাকআপ তৈরি করা যায়নি: " + ex.Message);
        }
        finally
        {
            IsBackingUp = false;
            if (CurrentPage is SettingsViewModel { IsDirty: false } settings) settings.Load();
        }
    }

    public AppServices S { get; }

    public bool CanGoBack => _history.Count > 0;

    /// <summary>First screen: Settings on the very first run (new Excel file), otherwise the Dashboard.</summary>
    public void Start()
    {
        bool created;
        try
        {
            created = S.Store.CreateIfMissing();
        }
        catch (Exception ex)
        {
            Log.Error("Could not create the Excel file", ex);
            ShowError("এক্সেল ফাইল তৈরি করা যায়নি: " + ex.Message);
            return;
        }

        if (created)
        {
            ResetTo(new SettingsViewModel(S, firstRun: true));
            SetStatus("নতুন এক্সেল ফাইল তৈরি হয়েছে। আপনার তথ্য দিয়ে শুরু করুন।");
        }
        else
        {
            ResetTo(new DashboardViewModel(S));
        }
        StartWatching();
    }

    // ---------------- Navigation ----------------

    /// <summary>Opens a page and remembers the current one for Back.</summary>
    public void Navigate(PageBase page)
    {
        if (!ConfirmLeave()) return;
        if (CurrentPage is { } current) _history.Push(current);
        Show(page);
    }

    /// <summary>Opens a page in place of the current one (the current one is forgotten).</summary>
    public void Replace(PageBase page) => Show(page);

    /// <summary>Opens a page and clears the Back history (used by the left menu).</summary>
    public void ResetTo(PageBase page)
    {
        if (!ConfirmLeave()) return;
        _history.Clear();
        Show(page);
    }

    [RelayCommand]
    public void Back()
    {
        if (_history.Count == 0 || !ConfirmLeave()) return;
        Show(_history.Pop());
    }

    /// <summary>Goes back without asking; used after a form was saved.</summary>
    public void BackAfterSave()
    {
        if (_history.Count == 0) ResetTo(new DashboardViewModel(S));
        else Show(_history.Pop());
    }

    private void Show(PageBase page)
    {
        page.Main = this;
        try
        {
            page.Load();
        }
        catch (BharaException ex)
        {
            Log.Error("Page load failed", ex);
            ShowError(ex.Message);
            return;
        }
        CurrentPage = page;
        Section = page.Section;
        OnPropertyChanged(nameof(CanGoBack));
        UpdateHeader();
        UpdateBreadcrumb();
    }

    public bool ConfirmLeave(string question = "সংরক্ষণ না করে চলে যাবেন? যা লিখেছেন তা হারিয়ে যাবে।") =>
        CurrentPage is not { IsDirty: true } || Dialogs.Confirm(question);

    /// <summary>The Excel file can't be read: show the error screen. Nothing can be saved in this state.</summary>
    public void ShowError(string message)
    {
        _history.Clear();
        var page = new ErrorViewModel(S, message) { Main = this };
        page.Load();
        CurrentPage = page;
        Section = "";
        OnPropertyChanged(nameof(CanGoBack));
        Breadcrumb = "এক্সেল ফাইলে সমস্যা";
    }

    [RelayCommand] private void GoDashboard() => ResetTo(new DashboardViewModel(S));
    [RelayCommand] private void GoTenants() => ResetTo(new TenantListViewModel(S));
    [RelayCommand] private void GoRecords() => ResetTo(new RecordsViewModel(S));
    [RelayCommand] private void GoSettings() => ResetTo(new SettingsViewModel(S));

    /// <summary>F5: read the Excel file again.</summary>
    [RelayCommand]
    private void Reload()
    {
        if (CurrentPage is ErrorViewModel) { GoDashboard(); return; }
        if (CurrentPage is { IsDirty: false } page) Show(page);
    }

    public void SetStatus(string message) =>
        Status = $"{Bangla.ToBanglaDigits(DateTime.Now.ToString("HH:mm"))}  {message}";

    private void UpdateHeader()
    {
        try
        {
            var settings = S.Store.Load().Settings;
            HouseName = settings.HouseName;
            LandlordName = string.IsNullOrWhiteSpace(settings.LandlordName) ? "বাড়িওয়ালা" : settings.LandlordName;
            LandlordAvatar = Avatar.For("landlord", LandlordName);
            WindowTitle = string.IsNullOrWhiteSpace(settings.HouseName) ? "ভাড়ার হিসাব" : $"ভাড়ার হিসাব — {settings.HouseName}";
        }
        catch (BharaException)
        {
            // The error screen explains the problem.
        }
        var saved = S.Store.LastSaved is { } t ? $"  ·  শেষ সংরক্ষণ {Bangla.ToBanglaDigits(t.ToString("HH:mm"))}" : "";
        FileInfo = S.Paths.ExcelFile + saved;
    }

    // ---------------- Watching the Excel file ----------------

    /// <summary>When the landlord saves the file in Excel, reload it about a second later and refresh the screen.</summary>
    private void StartWatching()
    {
        _debounce = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _debounce.Tick += (_, _) =>
        {
            _debounce.Stop();
            OnExcelChanged();
        };

        _watcher = new FileSystemWatcher(S.Paths.Root, "*.xlsx")
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
            IncludeSubdirectories = false,
        };
        FileSystemEventHandler onChange = (_, e) => Poke(e.FullPath);
        _watcher.Changed += onChange;
        _watcher.Created += onChange;
        _watcher.Renamed += (_, e) => Poke(e.FullPath);
        _watcher.EnableRaisingEvents = true;
    }

    private void Poke(string path)
    {
        if (!string.Equals(Path.GetFileName(path), Path.GetFileName(S.Paths.ExcelFile), StringComparison.OrdinalIgnoreCase)) return;
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            _debounce?.Stop();
            _debounce?.Start();
        });
    }

    private void OnExcelChanged()
    {
        if (!S.Store.ChangedOnDisk()) return;   // our own save
        if (CurrentPage is ErrorViewModel)
        {
            GoDashboard();
            return;
        }
        if (CurrentPage is { IsDirty: true })
        {
            SetStatus("এক্সেল ফাইল বদলেছে। সংরক্ষণ করার সময় নতুন তথ্যের সাথে মিলিয়ে নেওয়া হবে।");
            return;
        }
        if (CurrentPage is { } page)
        {
            Show(page);
            SetStatus("এক্সেল ফাইল থেকে নতুন তথ্য নেওয়া হয়েছে।");
        }
    }

    // ---------------- Shared actions ----------------

    /// <summary>Runs a change; shows Bangla messages for known problems. Returns false if it failed.</summary>
    public bool TryRun(Action action)
    {
        try
        {
            action();
            UpdateHeader();
            return true;
        }
        catch (BharaException ex)
        {
            Dialogs.Error(ex.Message);
            return false;
        }
        catch (Exception ex)
        {
            Log.Error("Action failed", ex);
            Dialogs.Error("একটি সমস্যা হয়েছে। বিস্তারিত bhara.log ফাইলে লেখা আছে।");
            return false;
        }
    }

    /// <summary>Opens the print preview of a receipt.</summary>
    public void ShowReceipt(int receiptNo)
    {
        TryRun(() =>
        {
            var book = S.Store.Load();
            var payment = book.FindPayment(receiptNo) ?? throw new BharaException("রসিদটি খুঁজে পাওয়া যায়নি।");
            var tenant = book.FindTenant(payment.TenantId);
            var dueThisMonth = tenant is null ? 0 : RentCalculator.DueFor(tenant, book.Payments, payment.Month);
            var doc = ReceiptDocument.Build(payment, tenant, book.Settings, dueThisMonth);
            PrintPreviewWindow.Show($"রসিদ নং {Bangla.ReceiptNo(receiptNo)}", _ => doc);
        });
    }

    /// <summary>Deletes a payment after asking. Returns true if it was deleted.</summary>
    public bool DeletePayment(int receiptNo)
    {
        if (!Dialogs.Confirm($"রসিদ নং {Bangla.ReceiptNo(receiptNo)} মুছে ফেলবেন? এটি আর ফেরানো যাবে না।\n(শুধু ব্যাকআপ থেকে ফিরিয়ে আনা যাবে।)"))
            return false;
        var ok = TryRun(() => S.Store.Mutate(b =>
        {
            if (!b.RemovePayment(receiptNo)) throw new BharaException("রসিদটি খুঁজে পাওয়া যায়নি।");
        }));
        if (ok) SetStatus($"রসিদ নং {Bangla.ReceiptNo(receiptNo)} মুছে ফেলা হয়েছে।");
        return ok;
    }

    public static string TenantLabel(Tenant t) => string.IsNullOrWhiteSpace(t.Unit) ? t.Name : $"{t.Name} ({t.Unit})";
}
