using Bhara.Core.Models;
using ClosedXML.Excel;

namespace Bhara.Core.Excel;

/// <summary>
/// The only way the app reads or writes the Excel file (technical design §6.3–6.4).
/// Reads are cached until the file changes on disk. Every save re-reads the file first,
/// refuses if Excel has it open, backs it up, then replaces it in one step.
/// </summary>
public sealed class ExcelStore(string filePath, BackupService backup)
{
    private readonly object _gate = new();
    private Book? _cache;
    private DateTime _stampUtc;
    private long _length;

    public string FilePath { get; } = filePath;
    public DateTime? LastSaved { get; private set; }

    /// <summary>Creates a new file with empty sheets and the sample contract. Returns false if it already exists.</summary>
    public bool CreateIfMissing()
    {
        lock (_gate)
        {
            if (File.Exists(FilePath)) return false;
            ExcelWriter.CreateNew(FilePath);
            return true;
        }
    }

    /// <summary>The current data. Treat it as read-only: change data only through <see cref="Mutate{T}"/>.</summary>
    public Book Load()
    {
        lock (_gate)
        {
            var fi = new FileInfo(FilePath);
            if (!fi.Exists) throw new ExcelFormatException($"এক্সেল ফাইলটি পাওয়া যায়নি: {FilePath}");
            if (_cache is not null && fi.LastWriteTimeUtc == _stampUtc && fi.Length == _length) return _cache;

            using var wb = Open();
            var book = ExcelReader.Read(wb);
            Remember(book);
            return book;
        }
    }

    /// <summary>True if the file was changed by someone else (for example, saved in Excel) since it was last read.</summary>
    public bool ChangedOnDisk()
    {
        lock (_gate)
        {
            var fi = new FileInfo(FilePath);
            return _cache is null || !fi.Exists || fi.LastWriteTimeUtc != _stampUtc || fi.Length != _length;
        }
    }

    /// <summary>Applies a change to a fresh copy of the file and saves it safely.</summary>
    public T Mutate<T>(Func<Book, T> change)
    {
        lock (_gate)
        {
            EnsureNotLocked();
            using var wb = Open();
            var book = ExcelReader.Read(wb);
            var result = change(book);
            ExcelWriter.Sync(wb, book);

            backup.BackupExcel(FilePath);

            var tmp = FilePath + ".tmp";
            try
            {
                using (var ms = new MemoryStream())
                {
                    wb.SaveAs(ms);
                    File.WriteAllBytes(tmp, ms.ToArray());
                }
                File.Replace(tmp, FilePath, null);
            }
            catch (IOException ex)
            {
                TryDelete(tmp);
                if (IsLockError(ex)) throw new ExcelLockedException();
                throw;
            }
            catch (UnauthorizedAccessException)
            {
                TryDelete(tmp);
                throw new ExcelLockedException();
            }

            Remember(book);
            LastSaved = DateTime.Now;
            return result;
        }
    }

    public void Mutate(Action<Book> change) => Mutate(book => { change(book); return true; });

    private void Remember(Book book)
    {
        var fi = new FileInfo(FilePath);
        _cache = book;
        _stampUtc = fi.LastWriteTimeUtc;
        _length = fi.Length;
    }

    /// <summary>Reads the whole file into memory, sharing it with Excel if Excel has it open.</summary>
    private XLWorkbook Open()
    {
        try
        {
            var ms = new MemoryStream();
            using (var fs = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                fs.CopyTo(ms);
            ms.Position = 0;
            return new XLWorkbook(ms);
        }
        catch (Exception ex) when (ex is not BharaException)
        {
            throw new ExcelFormatException("এক্সেল ফাইলটি পড়া যাচ্ছে না। ব্যাকআপ ফোল্ডার থেকে আগের ফাইলটি ফিরিয়ে আনুন।", ex);
        }
    }

    /// <summary>Excel opens the file so that nobody else may write to it; asking for exclusive access detects that.</summary>
    private void EnsureNotLocked()
    {
        try
        {
            using var fs = new FileStream(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
        catch (FileNotFoundException)
        {
            throw new ExcelFormatException($"এক্সেল ফাইলটি পাওয়া যায়নি: {FilePath}");
        }
        catch (IOException ex) when (IsLockError(ex))
        {
            throw new ExcelLockedException();
        }
        catch (UnauthorizedAccessException)
        {
            throw new ExcelLockedException();
        }
    }

    /// <summary>Windows error 32 (sharing violation), 33 (lock violation) or 5 (access denied).</summary>
    private static bool IsLockError(IOException ex) => (ex.HResult & 0xFFFF) is 32 or 33 or 5;

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch { /* best effort */ }
    }
}
