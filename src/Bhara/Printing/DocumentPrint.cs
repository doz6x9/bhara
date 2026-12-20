using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Bhara.Printing;

/// <summary>Prints one uploaded document: an image scaled to fit A4, or every page of a PDF.</summary>
public static class DocumentPrint
{
    public static async Task<FixedDocument> BuildAsync(string path)
    {
        IReadOnlyList<ImageSource> pages = path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
            ? await ImageLoader.PdfPagesAsync(path)
            : [await Task.Run(() => ImageLoader.LoadImage(path, null))];

        var doc = Paper.NewFixedDocument();
        var margin = Paper.Mm(10);
        foreach (var page in pages)
        {
            var holder = new Grid { Background = Brushes.White };
            holder.Children.Add(new Image
            {
                Source = page,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(margin),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
            });
            Paper.AddPage(doc, holder);
        }
        return doc;
    }
}
