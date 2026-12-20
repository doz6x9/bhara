using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Bhara.Core;
using Bhara.Core.Models;

namespace Bhara.Printing;

/// <summary>The rental contract: title, filled paragraphs and signatures, paginated to A4 (functional spec §3.7).</summary>
public static class ContractDocument
{
    public static FlowDocument Build(Tenant tenant, Settings settings, IReadOnlyList<string> paragraphs, IReadOnlyList<ImageSource>? nidImages)
    {
        var doc = FlowDocuments.NewA4();
        var values = ContractFiller.Values(tenant, settings, DateOnly.FromDateTime(DateTime.Today));

        if (!string.IsNullOrWhiteSpace(settings.HouseName))
            doc.Blocks.Add(new Paragraph(new Run(settings.HouseName)) { TextAlignment = TextAlignment.Center, FontSize = 13, Foreground = Paper.Grey, Margin = new Thickness(0) });
        doc.Blocks.Add(new Paragraph(new Run(ContractFiller.Title))
        {
            TextAlignment = TextAlignment.Center,
            FontSize = 22,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 4, 0, 18),
        });

        foreach (var text in paragraphs)
            doc.Blocks.Add(new Paragraph(new Run(ContractFiller.Fill(text, values)))
            {
                TextAlignment = TextAlignment.Justify,
                Margin = new Thickness(0, 0, 0, 10),
                LineHeight = 26,
            });

        // Signature block, kept together on one page.
        var signs = new Grid { Margin = new Thickness(0, 46, 0, 0) };
        signs.ColumnDefinitions.Add(new ColumnDefinition());
        signs.ColumnDefinitions.Add(new ColumnDefinition());
        signs.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        signs.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
        signs.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Place(signs, Paper.Signature($"বাড়িওয়ালা\n{Name(settings.LandlordName)}"), 0, 0);
        Place(signs, Paper.Signature($"ভাড়াটিয়া\n{Name(tenant.Name)}"), 0, 1);
        Place(signs, Paper.Signature("সাক্ষী ১"), 2, 0);
        Place(signs, Paper.Signature("সাক্ষী ২"), 2, 1);
        TextElement.SetFontFamily(signs, Paper.Font);
        doc.Blocks.Add(new BlockUIContainer(signs));

        // Optional last page: copy of the NID (front and back).
        if (nidImages is { Count: > 0 })
        {
            var section = new Section { BreakPageBefore = true };
            section.Blocks.Add(new Paragraph(new Run($"এনআইডির কপি — {tenant.Name}")) { FontSize = 16, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center });
            var maxHeight = (Paper.Height - 2 * Paper.Mm(15) - 80) / Math.Max(1, nidImages.Count);
            foreach (var img in nidImages)
                section.Blocks.Add(new BlockUIContainer(new Image
                {
                    Source = img,
                    Stretch = Stretch.Uniform,
                    MaxHeight = Math.Min(maxHeight, 470),
                    MaxWidth = Paper.Width - 2 * Paper.Mm(15),
                    Margin = new Thickness(0, 8, 0, 8),
                }));
            doc.Blocks.Add(section);
        }
        return doc;
    }

    private static string Name(string name) => string.IsNullOrWhiteSpace(name) ? "" : $"({name})";

    private static void Place(Grid grid, UIElement element, int row, int column)
    {
        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
        grid.Children.Add(element);
    }
}

/// <summary>Shared setup for flowing (multi-page) A4 documents.</summary>
internal static class FlowDocuments
{
    public static FlowDocument NewA4() => new()
    {
        PageWidth = Paper.Width,
        PageHeight = Paper.Height,
        PagePadding = new Thickness(Paper.Mm(18), Paper.Mm(16), Paper.Mm(18), Paper.Mm(16)),
        ColumnWidth = double.PositiveInfinity,
        FontFamily = Paper.Font,
        FontSize = 14.5,
        Foreground = Paper.Ink,
        Background = Brushes.White,
        IsOptimalParagraphEnabled = true,
    };
}
