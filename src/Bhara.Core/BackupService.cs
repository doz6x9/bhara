using System.Globalization;
using System.IO.Compression;

namespace Bhara.Core;

/// <summary>Excel backups before every save, and the full backup .zip (functional spec §3.10, §4.4).</summary>
public sealed class BackupService(string backupDir, int keep = 200)
{
    private const string ExcelPrefix = "ভাড়ার-হিসাব-";

    public string Dir { get; } = backupDir;

    private static string Stamp() => DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);

    /// <summary>Copies the Excel file into backup\ and keeps only the newest <c>keep</c> copies.</summary>
    public string BackupExcel(string excelFile)
    {
        Directory.CreateDirectory(Dir);
        var dest = UniquePath(Path.Combine(Dir, ExcelPrefix + Stamp() + ".xlsx"));
        using (var src = new FileStream(excelFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var dst = new FileStream(dest, FileMode.CreateNew, FileAccess.Write))
            src.CopyTo(dst);

        foreach (var old in ExcelBackups().Skip(keep)) TryDelete(old);
        return dest;
    }

    /// <summary>Excel backups, newest first.</summary>
    public IReadOnlyList<string> ExcelBackups() =>
        Directory.Exists(Dir)
            ? Directory.GetFiles(Dir, ExcelPrefix + "*.xlsx").OrderByDescending(f => f, StringComparer.Ordinal).ToList()
            : [];

    public string DefaultFullBackupPath() => Path.Combine(Dir, $"সম্পূর্ণ-ব্যাকআপ-{Stamp()}.zip");

    /// <summary>One .zip with the Excel file and the whole documents folder. Works while Excel has the file open.</summary>
    public string CreateFullBackup(string excelFile, string documentsDir, string zipPath, IProgress<double>? progress = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(zipPath)!);
        var files = new List<(string Full, string Entry)> { (excelFile, Path.GetFileName(excelFile)) };
        if (Directory.Exists(documentsDir))
        {
            var folderName = Path.GetFileName(documentsDir.TrimEnd(Path.DirectorySeparatorChar));
            foreach (var f in Directory.EnumerateFiles(documentsDir, "*", SearchOption.AllDirectories))
                files.Add((f, (folderName + "/" + Path.GetRelativePath(documentsDir, f)).Replace('\\', '/')));
        }

        var tmp = zipPath + ".tmp";
        try
        {
            using (var zipStream = new FileStream(tmp, FileMode.Create, FileAccess.Write))
            using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Create))
            {
                for (var i = 0; i < files.Count; i++)
                {
                    var entry = zip.CreateEntry(files[i].Entry, CompressionLevel.Optimal);
                    using (var es = entry.Open())
                    using (var fs = new FileStream(files[i].Full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                        fs.CopyTo(es);
                    progress?.Report((i + 1) / (double)files.Count);
                }
            }
            File.Move(tmp, zipPath, overwrite: true);
        }
        catch
        {
            TryDelete(tmp);
            throw;
        }
        return zipPath;
    }

    private static string UniquePath(string path)
    {
        if (!File.Exists(path)) return path;
        var dir = Path.GetDirectoryName(path)!;
        var name = Path.GetFileNameWithoutExtension(path);
        var ext = Path.GetExtension(path);
        for (var i = 2; ; i++)
        {
            var candidate = Path.Combine(dir, $"{name}-{i}{ext}");
            if (!File.Exists(candidate)) return candidate;
        }
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch { /* best effort */ }
    }
}
