using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Bhara.Core.Documents;

public enum DocumentType { NidFront, NidBack, BirthCertificate, Photo, Other }

public static class DocumentTypes
{
    /// <summary>Type, Bangla label shown on screen, and the file-name prefix.</summary>
    public static readonly IReadOnlyList<(DocumentType Type, string Label, string Prefix)> All =
    [
        (DocumentType.NidFront, "এনআইডি (সামনে)", "এনআইডি-সামনে"),
        (DocumentType.NidBack, "এনআইডি (পেছনে)", "এনআইডি-পেছনে"),
        (DocumentType.BirthCertificate, "জন্ম নিবন্ধন সনদ", "জন্ম-নিবন্ধন"),
        (DocumentType.Photo, "ভাড়াটিয়ার ছবি", "ছবি"),
        (DocumentType.Other, "অন্যান্য", "অন্যান্য"),
    ];

    public static string Label(DocumentType type) => All.First(x => x.Type == type).Label;
    public static string Prefix(DocumentType type) => All.First(x => x.Type == type).Prefix;

    /// <summary>The type is read from the start of the file name; anything unknown is "অন্যান্য".</summary>
    public static DocumentType FromFileName(string fileName)
    {
        foreach (var (type, _, prefix) in All)
            if (fileName.StartsWith(prefix + "_", StringComparison.Ordinal) ||
                Path.GetFileNameWithoutExtension(fileName).Equals(prefix, StringComparison.Ordinal))
                return type;
        return DocumentType.Other;
    }
}

public sealed record TenantDocument(string FilePath, DocumentType Type, DateTime Added)
{
    public string FileName => Path.GetFileName(FilePath);
    public bool IsPdf => FilePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);
    public string TypeLabel => DocumentTypes.Label(Type);
}

/// <summary>
/// Tenant documents in per-tenant folders: কাগজপত্র\T001 - name\ (functional spec §3.11, §4.5).
/// The folder is the record; there is no Excel sheet for documents. Nothing is ever erased.
/// </summary>
public sealed class DocumentStore(string root)
{
    public const long MaxBytes = 10 * 1024 * 1024;
    public const string RecycleFolderName = "_মুছে-ফেলা";
    private static readonly string[] Allowed = [".jpg", ".jpeg", ".png", ".pdf"];

    public string Root { get; } = root;
    public string RecycleDir => Path.Combine(Root, RecycleFolderName);

    public static bool IsAllowedExtension(string path) =>
        Allowed.Contains(Path.GetExtension(path).ToLowerInvariant());

    /// <summary>The tenant's folder, found by ID ("T001" or "T001 - name"), or null if there isn't one yet.</summary>
    public string? FindFolder(string tenantId)
    {
        if (!Directory.Exists(Root)) return null;
        foreach (var dir in Directory.GetDirectories(Root))
        {
            var name = Path.GetFileName(dir);
            if (name.Equals(tenantId, StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith(tenantId + " - ", StringComparison.OrdinalIgnoreCase))
                return dir;
        }
        return null;
    }

    public static string FolderName(string tenantId, string tenantName)
    {
        var safe = SafeName(tenantName);
        return safe.Length == 0 ? tenantId : $"{tenantId} - {safe}";
    }

    /// <summary>Replaces characters Windows doesn't allow in names and limits the length.</summary>
    public static string SafeName(string name)
    {
        var sb = new StringBuilder(name.Length);
        foreach (var c in name) sb.Append(c < 32 || "\\/:*?\"<>|".Contains(c) ? '-' : c);
        var result = sb.ToString().Trim().TrimEnd('.', ' ');
        if (result.Length > 60) result = result[..60].TrimEnd('.', ' ');
        return result;
    }

    public string EnsureFolder(string tenantId, string tenantName)
    {
        Directory.CreateDirectory(Root);
        if (FindFolder(tenantId) is not null)
        {
            SyncFolderName(tenantId, tenantName);
            return FindFolder(tenantId)!;
        }
        var path = Path.Combine(Root, FolderName(tenantId, tenantName));
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>Renames the tenant's folder after the tenant is renamed. Returns false if Windows refused (a file is open); lookup is by ID, so nothing breaks.</summary>
    public bool SyncFolderName(string tenantId, string tenantName)
    {
        var current = FindFolder(tenantId);
        if (current is null) return true;
        var wanted = Path.Combine(Root, FolderName(tenantId, tenantName));
        if (string.Equals(current, wanted, StringComparison.Ordinal)) return true;
        try
        {
            if (string.Equals(current, wanted, StringComparison.OrdinalIgnoreCase))
            {
                // Only the letter case differs: move through a temporary name.
                var temp = current + "-" + Guid.NewGuid().ToString("N")[..6];
                Directory.Move(current, temp);
                Directory.Move(temp, wanted);
            }
            else
            {
                Directory.Move(current, wanted);
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn($"Could not rename documents folder '{current}' to '{wanted}': {ex.Message}");
            return false;
        }
    }

    public IReadOnlyList<TenantDocument> List(string tenantId)
    {
        var folder = FindFolder(tenantId);
        if (folder is null) return [];
        return Directory.GetFiles(folder)
            .Where(IsAllowedExtension)
            .Select(p => new TenantDocument(p, DocumentTypes.FromFileName(Path.GetFileName(p)), AddedTime(p)))
            .OrderBy(d => d.Added)
            .ToList();
    }

    /// <summary>Checks extension, size and the file's first bytes, so a renamed program is refused.</summary>
    public static void Validate(string source)
    {
        if (!IsAllowedExtension(source))
            throw new DocumentException("শুধু JPG, PNG বা PDF ফাইল আপলোড করা যাবে।");

        var fi = new FileInfo(source);
        if (!fi.Exists) throw new DocumentException("ফাইলটি পাওয়া যায়নি।");
        if (fi.Length == 0) throw new DocumentException("ফাইলটি খালি।");
        if (fi.Length > MaxBytes) throw new DocumentException("ফাইলটি ১০ MB-এর বেশি বড়।");

        var head = new byte[8];
        int read;
        using (var fs = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            read = fs.Read(head, 0, head.Length);

        var ext = Path.GetExtension(source).ToLowerInvariant();
        var ok = ext switch
        {
            ".jpg" or ".jpeg" => read >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF,
            ".png" => read >= 8 && head.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".pdf" => read >= 4 && head[0] == '%' && head[1] == 'P' && head[2] == 'D' && head[3] == 'F',
            _ => false,
        };
        if (!ok) throw new DocumentException("ফাইলটি সঠিক ছবি বা PDF নয়, অথবা নষ্ট হয়ে গেছে।");
    }

    /// <summary>Copies the file into the tenant's folder as "type_date_time.ext". The original is not touched.</summary>
    public TenantDocument Add(string tenantId, string tenantName, string source, DocumentType type)
    {
        Validate(source);
        var folder = EnsureFolder(tenantId, tenantName);
        var now = DateTime.Now;
        var baseName = $"{DocumentTypes.Prefix(type)}_{now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture)}";
        var dest = UniqueFile(folder, baseName, Path.GetExtension(source).ToLowerInvariant());
        var part = dest + ".part";
        File.Copy(source, part, overwrite: true);
        File.Move(part, dest);
        return new TenantDocument(dest, type, now);
    }

    /// <summary>Moves the document to _মুছে-ফেলা\T001\. It is never erased.</summary>
    public string Recycle(TenantDocument doc, string tenantId)
    {
        var dir = Path.Combine(RecycleDir, tenantId);
        Directory.CreateDirectory(dir);
        var dest = UniqueFile(dir, Path.GetFileNameWithoutExtension(doc.FilePath), Path.GetExtension(doc.FilePath));
        File.Move(doc.FilePath, dest);
        return dest;
    }

    public long TotalBytes() =>
        Directory.Exists(Root)
            ? Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length)
            : 0;

    private static DateTime AddedTime(string path)
    {
        var m = Regex.Match(Path.GetFileNameWithoutExtension(path), @"_(\d{4}-\d{2}-\d{2}_\d{6})");
        if (m.Success && DateTime.TryParseExact(m.Groups[1].Value, "yyyy-MM-dd_HHmmss",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return dt;
        return File.GetCreationTime(path);
    }

    private static string UniqueFile(string dir, string baseName, string ext)
    {
        var path = Path.Combine(dir, baseName + ext);
        for (var i = 2; File.Exists(path); i++) path = Path.Combine(dir, $"{baseName}-{i}{ext}");
        return path;
    }
}
