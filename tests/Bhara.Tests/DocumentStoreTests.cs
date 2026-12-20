using System.IO.Compression;
using Bhara.Core;
using Bhara.Core.Documents;

namespace Bhara.Tests;

public sealed class DocumentStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "bhara-docs-" + Guid.NewGuid().ToString("N"));
    private readonly string _src;
    private readonly DocumentStore _docs;

    public DocumentStoreTests()
    {
        _src = Path.Combine(_dir, "source");
        Directory.CreateDirectory(_src);
        _docs = new DocumentStore(Path.Combine(_dir, "কাগজপত্র"));
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* temp */ }
    }

    private string MakeFile(string name, byte[] head, int size = 1024)
    {
        var path = Path.Combine(_src, name);
        var bytes = new byte[size];
        head.CopyTo(bytes, 0);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    private string Jpg(string name = "nid.jpg") => MakeFile(name, [0xFF, 0xD8, 0xFF, 0xE0]);
    private string Png(string name = "nid.png") => MakeFile(name, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
    private string Pdf(string name = "birth.pdf") => MakeFile(name, "%PDF-1.7"u8.ToArray());

    [Fact]
    public void Adds_documents_into_a_per_tenant_folder()
    {
        var a = _docs.Add("T001", "রহিম উদ্দিন", Jpg(), DocumentType.NidFront);
        var b = _docs.Add("T001", "রহিম উদ্দিন", Pdf(), DocumentType.BirthCertificate);
        _docs.Add("T001", "রহিম উদ্দিন", Png(), DocumentType.NidBack);

        var folder = _docs.FindFolder("T001");
        Assert.Equal("T001 - রহিম উদ্দিন", Path.GetFileName(folder));
        Assert.StartsWith("এনআইডি-সামনে_", a.FileName);
        Assert.True(b.IsPdf);

        var list = _docs.List("T001");
        Assert.Equal(3, list.Count);
        Assert.Contains(list, d => d.Type == DocumentType.BirthCertificate);
        Assert.True(File.Exists(Path.Combine(_src, "nid.jpg")));   // original untouched
    }

    [Fact]
    public void Refuses_wrong_files()
    {
        var exe = MakeFile("virus.jpg", [0x4D, 0x5A]);              // a program renamed to .jpg
        Assert.Throws<DocumentException>(() => _docs.Add("T001", "x", exe, DocumentType.Other));

        var big = MakeFile("big.jpg", [0xFF, 0xD8, 0xFF], 11 * 1024 * 1024);
        var ex = Assert.Throws<DocumentException>(() => _docs.Add("T001", "x", big, DocumentType.Other));
        Assert.Contains("১০ MB", ex.Message);

        var doc = MakeFile("letter.docx", [0x50, 0x4B]);
        Assert.Throws<DocumentException>(() => _docs.Add("T001", "x", doc, DocumentType.Other));
    }

    [Fact]
    public void Folder_follows_a_tenant_rename()
    {
        _docs.Add("T002", "করিম", Jpg(), DocumentType.Photo);
        Assert.True(_docs.SyncFolderName("T002", "করিম মিয়া"));
        Assert.Equal("T002 - করিম মিয়া", Path.GetFileName(_docs.FindFolder("T002")));
        Assert.Single(_docs.List("T002"));
    }

    [Fact]
    public void Unsafe_characters_are_replaced_in_folder_names()
    {
        Assert.Equal("T003 - a-b-c", DocumentStore.FolderName("T003", "a/b:c"));
        Assert.Equal("T003", DocumentStore.FolderName("T003", "   "));
    }

    [Fact]
    public void Delete_moves_to_recycle_folder()
    {
        var d = _docs.Add("T001", "রহিম", Jpg(), DocumentType.NidFront);
        var moved = _docs.Recycle(d, "T001");
        Assert.Empty(_docs.List("T001"));
        Assert.True(File.Exists(moved));
        Assert.Contains(DocumentStore.RecycleFolderName, moved);
    }

    [Fact]
    public void Full_backup_contains_excel_and_documents_even_while_excel_is_open()
    {
        _docs.Add("T001", "রহিম", Jpg(), DocumentType.NidFront);
        var excel = Path.Combine(_dir, "ভাড়ার-হিসাব.xlsx");
        File.WriteAllBytes(excel, [1, 2, 3]);
        var backup = new BackupService(Path.Combine(_dir, "backup"));

        string zip;
        using (new FileStream(excel, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
            zip = backup.CreateFullBackup(excel, _docs.Root, backup.DefaultFullBackupPath());

        using var archive = ZipFile.OpenRead(zip);
        var names = archive.Entries.Select(e => e.FullName).ToList();
        Assert.Contains("ভাড়ার-হিসাব.xlsx", names);
        Assert.Contains(names, n => n.StartsWith("কাগজপত্র/T001 - রহিম/এনআইডি-সামনে_", StringComparison.Ordinal));
    }
}
