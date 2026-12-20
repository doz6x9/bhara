using Bhara.Core;
using Bhara.Core.Documents;
using Bhara.Core.Excel;

namespace Bhara;

/// <summary>The app's shared services, created once at start-up.</summary>
public sealed class AppServices
{
    public AppServices(AppPaths paths)
    {
        Paths = paths;
        Backup = new BackupService(paths.BackupDir);
        Store = new ExcelStore(paths.ExcelFile, Backup);
        Documents = new DocumentStore(paths.DocumentsDir);
    }

    public AppPaths Paths { get; }
    public BackupService Backup { get; }
    public ExcelStore Store { get; }
    public DocumentStore Documents { get; }
}
