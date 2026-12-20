using System.IO.Packaging;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Xps.Packaging;
using Bhara.Core;

namespace Bhara.Printing;

/// <summary>
/// Shows a document before printing. Flowing documents (contract, records) are paginated to A4
/// through an in-memory XPS document so the preview matches the printout exactly.
/// </summary>
public partial class PrintPreviewWindow : Window
{
    private readonly string _title;
    private readonly Func<bool, IDocumentPaginatorSource> _build;
    private InMemoryXps? _xps;
    private IDocumentPaginatorSource? _current;

    private PrintPreviewWindow(string title, Func<bool, IDocumentPaginatorSource> build, string? optionLabel)
    {
        InitializeComponent();
        Backdrop.Apply(this);   // dark or light window frame, matching Windows
        _title = title;
        _build = build;
        Title = title;
        if (optionLabel is not null)
        {
            OptionBox.Content = optionLabel;
            OptionBox.Visibility = Visibility.Visible;
        }
        Closed += (_, _) => _xps?.Dispose();
        // The viewer's built-in "Type text to find..." box is English and not needed for receipts: hide it.
        Viewer.Loaded += (_, _) =>
        {
            if (Viewer.Template?.FindName("PART_FindToolBarHost", Viewer) is FrameworkElement find)
                find.Visibility = Visibility.Collapsed;
        };
        Rebuild();
    }

    /// <summary>Opens the preview. <paramref name="build"/> gets the tick-box value (false when there is no tick box).</summary>
    public static void Show(string title, Func<bool, IDocumentPaginatorSource> build, string? optionLabel = null)
    {
        var window = new PrintPreviewWindow(title, build, optionLabel) { Owner = Application.Current.MainWindow };
        window.ShowDialog();
    }

    private void Rebuild()
    {
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            var source = _build(OptionBox.IsChecked == true);
            _xps?.Dispose();
            _xps = null;
            if (source is FlowDocument flow)
            {
                _xps = InMemoryXps.From(((IDocumentPaginatorSource)flow).DocumentPaginator, new Size(Paper.Width, Paper.Height));
                _current = _xps.Sequence;
            }
            else
            {
                _current = source;
            }
            Viewer.Document = _current;
            Viewer.FitToWidth();
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
    }

    private void OnOptionChanged(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) Rebuild();
    }

    private void OnPrint(object sender, ExecutedRoutedEventArgs e)
    {
        if (_current is null) return;
        var dialog = new PrintDialog { UserPageRangeEnabled = true };
        if (dialog.ShowDialog() != true) return;
        try
        {
            dialog.PrintDocument(_current.DocumentPaginator, _title);
        }
        catch (Exception ex)
        {
            Log.Error("Printing failed", ex);
            Dialogs.Error("প্রিন্ট করা যায়নি: " + ex.Message);
        }
    }

    private void OnClose(object sender, ExecutedRoutedEventArgs e) => Close();

    /// <summary>A flowing document rendered to fixed A4 pages, kept in memory while the preview is open.</summary>
    private sealed class InMemoryXps : IDisposable
    {
        private readonly MemoryStream _stream;
        private readonly Package _package;
        private readonly Uri _uri;
        private readonly XpsDocument _xps;

        private InMemoryXps(MemoryStream stream, Package package, Uri uri, XpsDocument xps)
        {
            _stream = stream;
            _package = package;
            _uri = uri;
            _xps = xps;
            Sequence = xps.GetFixedDocumentSequence();
        }

        public FixedDocumentSequence Sequence { get; }

        public static InMemoryXps From(DocumentPaginator paginator, Size pageSize)
        {
            paginator.PageSize = pageSize;
            var stream = new MemoryStream();
            var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
            var uri = new Uri($"pack://bhara-{Guid.NewGuid():N}.xps");
            PackageStore.AddPackage(uri, package);
            var xps = new XpsDocument(package, CompressionOption.NotCompressed, uri.AbsoluteUri);
            XpsDocument.CreateXpsDocumentWriter(xps).Write(paginator);
            return new InMemoryXps(stream, package, uri, xps);
        }

        public void Dispose()
        {
            try
            {
                _xps.Close();
                PackageStore.RemovePackage(_uri);
                _package.Close();
                _stream.Dispose();
            }
            catch
            {
                // Closing the preview must not fail.
            }
        }
    }
}
