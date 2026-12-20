using CommunityToolkit.Mvvm.Input;

namespace Bhara.ViewModels;

/// <summary>Shown when the Excel file can't be read. Nothing is saved in this state.</summary>
public sealed partial class ErrorViewModel(AppServices services, string message) : PageBase(services)
{
    public override string Section => "";
    public string Message { get; } = message;
    public string FilePath => S.Paths.ExcelFile;
    public string BackupDir => S.Paths.BackupDir;

    protected override void OnLoad() { }

    [RelayCommand] private void Retry() => Main.ResetTo(new DashboardViewModel(S));

    [RelayCommand]
    private void OpenBackupFolder()
    {
        Directory.CreateDirectory(S.Paths.BackupDir);
        Dialogs.OpenInShell(S.Paths.BackupDir);
    }

    [RelayCommand] private void OpenFolder() => Dialogs.OpenInShell(S.Paths.Root);
}
