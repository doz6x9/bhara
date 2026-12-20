using Bhara.Core.Excel;

namespace Bhara.Core;

/// <summary>Everything lives next to bhara.exe, so copying the folder moves all data (functional spec §4.6).</summary>
public sealed class AppPaths(string root)
{
    public string Root { get; } = root.TrimEnd(Path.DirectorySeparatorChar);
    public string ExcelFile => Path.Combine(Root, Schema.FileName);
    public string BackupDir => Path.Combine(Root, "backup");
    public string DocumentsDir => Path.Combine(Root, "কাগজপত্র");
    public string LogFile => Path.Combine(Root, "bhara.log");

    /// <summary>The folder bhara.exe runs from (also correct for a single-file app).</summary>
    public static AppPaths ForExe() => new(AppContext.BaseDirectory);

    /// <summary>False when the folder can't be written, for example under C:\Program Files.</summary>
    public bool CanWrite()
    {
        try
        {
            var probe = Path.Combine(Root, $".write-test-{Guid.NewGuid():N}.tmp");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
