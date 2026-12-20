using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using Bhara.Core;
using Bhara.Core.Models;
using Bhara.ViewModels;

namespace Bhara.Printing;

/// <summary>Printable list of payments as shown on the হিসাব screen.</summary>
public static class RecordsDocument
{
    public static FlowDocument Build(string title, Settings settings, IReadOnlyList<PaymentRow> rows, string total, string count)
    {
        var doc = FlowDocuments.NewA4();
        doc.FontSize = 12.5;
        doc.PagePadding = new Thickness(Paper.Mm(12));

        if (!string.IsNullOrWhiteSpace(settings.HouseName))
            doc.Blocks.Add(new Paragraph(new Run(settings.HouseName)) { FontSize = 13, Foreground = Paper.Grey, Margin = new Thickness(0) });
        doc.Blocks.Add(new Paragraph(new Run(title)) { FontSize = 18, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 2, 0, 4) });
        doc.Blocks.Add(new Paragraph(new Run($"প্রিন্টের তারিখ: {Bangla.Date(DateOnly.FromDateTime(DateTime.Today))}")) { FontSize = 11, Foreground = Paper.Grey });

        var table = new Table { CellSpacing = 0, BorderBrush = Paper.Line, BorderThickness = new Thickness(0.6) };
        double[] widths = [60, 80, 150, 55, 100, 80, 80, 120];
        foreach (var w in widths) table.Columns.Add(new TableColumn { Width = new GridLength(w) });

        var group = new TableRowGroup();
        group.Rows.Add(Row(true, "রসিদ নং", "তারিখ", "ভাড়াটিয়া", "ফ্ল্যাট", "ভাড়ার মাস", "টাকা", "মাধ্যম", "নোট"));
        foreach (var r in rows)
            group.Rows.Add(Row(false, r.Receipt, r.Date, r.TenantName, r.Unit, r.Month, r.Amount, r.Method, r.Note));
        table.RowGroups.Add(group);
        doc.Blocks.Add(table);

        doc.Blocks.Add(new Paragraph(new Run($"{count}    মোট: {total}"))
        {
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            TextAlignment = TextAlignment.Right,
            Margin = new Thickness(0, 10, 0, 0),
        });
        return doc;
    }

    private static TableRow Row(bool header, params string[] cells)
    {
        var row = new TableRow();
        if (header) row.Background = new SolidColorBrush(Color.FromRgb(0xEE, 0xEE, 0xEE));
        foreach (var c in cells)
            row.Cells.Add(new TableCell(new Paragraph(new Run(c)) { Margin = new Thickness(0) })
            {
                Padding = new Thickness(4, 3, 4, 3),
                BorderBrush = Paper.Line,
                BorderThickness = new Thickness(0, 0, 0.5, 0.5),
                FontWeight = header ? FontWeights.SemiBold : FontWeights.Normal,
            });
        return row;
    }
}
