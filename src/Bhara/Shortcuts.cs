namespace Bhara;

/// <summary>
/// Puts the app in the Start menu (All apps and Start search) and, if wanted, on the desktop,
/// by creating ordinary Windows shortcuts for the current user. No installer or admin rights needed.
/// Windows doesn't let programs pin themselves to Start; the user does that with one right-click.
/// </summary>
public static class Shortcuts
{
    private const string Name = "ভাড়ার হিসাব";

    public static string ExePath => Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "bhara.exe");

    public static string StartMenuPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk");

    public static string DesktopPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Name + ".lnk");

    public static bool InStartMenu => File.Exists(StartMenuPath);
    public static bool OnDesktop => File.Exists(DesktopPath);

    public static void AddToStartMenu() => Create(StartMenuPath);
    public static void AddToDesktop() => Create(DesktopPath);

    /// <summary>Creates (or updates) a shortcut to this bhara.exe, using its own icon.</summary>
    private static void Create(string linkPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(linkPath)!);
        var shellType = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("WScript.Shell is not available.");
        dynamic shell = Activator.CreateInstance(shellType)!;
        try
        {
            dynamic link = shell.CreateShortcut(linkPath);
            link.TargetPath = ExePath;
            link.WorkingDirectory = Path.GetDirectoryName(ExePath);
            link.IconLocation = ExePath + ",0";
            link.Description = "ভাড়াটিয়া ও ভাড়ার হিসাব";
            link.Save();
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
        }
    }
}
