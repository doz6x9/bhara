using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;

namespace Bhara.Printing;

/// <summary>A4 page size and small building blocks shared by the printed documents.</summary>
internal static class Paper
{
    /// <summary>A4 in WPF units (1/96 inch): 210 × 297 mm.</summary>
    public const double Width = 793.7;
    public const double Height = 1122.5;

    public static double Mm(double mm) => mm * 96 / 25.4;

    public static readonly FontFamily Font = new("Nirmala UI, Vrinda, Segoe UI");
    public static readonly Brush Ink = Brushes.Black;
    public static readonly Brush Grey = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55));
    public static readonly Brush Line = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99));

    public static FixedDocument NewFixedDocument()
    {
        var doc = new FixedDocument();
        doc.DocumentPaginator.PageSize = new Size(Width, Height);
        return doc;
    }

    /// <summary>Adds an A4 page holding one element that fills it.</summary>
    public static void AddPage(FixedDocument doc, FrameworkElement content)
    {
        var page = new FixedPage { Width = Width, Height = Height, Background = Brushes.White };
        content.Width = Width;
        content.Height = Height;
        TextElement.SetFontFamily(content, Font);
        page.Children.Add(content);
        page.Measure(new Size(Width, Height));
        page.Arrange(new Rect(0, 0, Width, Height));
        page.UpdateLayout();

        var pc = new PageContent();
        ((IAddChild)pc).AddChild(page);
        doc.Pages.Add(pc);
    }

    public static TextBlock Text(string text, double size = 14, FontWeight? weight = null, TextAlignment align = TextAlignment.Left, Brush? brush = null) => new()
    {
        Text = text,
        FontSize = size,
        FontWeight = weight ?? FontWeights.Normal,
        TextAlignment = align,
        Foreground = brush ?? Ink,
        TextWrapping = TextWrapping.Wrap,
    };

    /// <summary>A labelled signature line.</summary>
    public static FrameworkElement Signature(string label)
    {
        var panel = new StackPanel { Margin = new Thickness(12, 0, 12, 0) };
        panel.Children.Add(new Border { BorderBrush = Ink, BorderThickness = new Thickness(0, 0, 0, 1), Height = 34 });
        panel.Children.Add(Text(label, 13, align: TextAlignment.Center));
        return panel;
    }
}
