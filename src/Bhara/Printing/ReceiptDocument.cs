using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Bhara.Core;
using Bhara.Core.Models;

namespace Bhara.Printing;

/// <summary>Receipt: one A4 page with two identical copies and a dashed cut line (functional spec §3.6).</summary>
public static class ReceiptDocument
{
    public static FixedDocument Build(Payment payment, Tenant? tenant, Settings settings, long dueThisMonth)
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition());
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition());

        var top = Copy(payment, tenant, settings, dueThisMonth, "বাড়িওয়ালার কপি");
        var bottom = Copy(payment, tenant, settings, dueThisMonth, "ভাড়াটিয়ার কপি");
        var cut = new Grid { Margin = new Thickness(Paper.Mm(8), 0, Paper.Mm(8), 0) };
        cut.Children.Add(new System.Windows.Shapes.Line
        {
            X1 = 0, X2 = Paper.Width - Paper.Mm(16), Y1 = 6, Y2 = 6,
            Stroke = Paper.Line, StrokeThickness = 1, StrokeDashArray = [6, 4],
        });
        cut.Children.Add(new TextBlock
        {
            Text = " ✂ এখানে কাটুন ", FontSize = 10, Foreground = Paper.Grey, Background = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
        });

        Grid.SetRow(top, 0);
        Grid.SetRow(cut, 1);
        Grid.SetRow(bottom, 2);
        grid.Children.Add(top);
        grid.Children.Add(cut);
        grid.Children.Add(bottom);

        var doc = Paper.NewFixedDocument();
        Paper.AddPage(doc, grid);
        return doc;
    }

    private static FrameworkElement Copy(Payment p, Tenant? t, Settings s, long dueThisMonth, string copyLabel)
    {
        var body = new StackPanel();

        // Header: house, address, landlord
        body.Children.Add(Paper.Text(string.IsNullOrWhiteSpace(s.HouseName) ? "ভাড়ার রসিদ" : s.HouseName, 20, FontWeights.Bold, TextAlignment.Center));
        if (!string.IsNullOrWhiteSpace(s.HouseAddress))
            body.Children.Add(Paper.Text(s.HouseAddress, 12.5, align: TextAlignment.Center, brush: Paper.Grey));
        var landlord = string.Join("  ·  ", new[]
        {
            string.IsNullOrWhiteSpace(s.LandlordName) ? "" : "বাড়িওয়ালা: " + s.LandlordName,
            string.IsNullOrWhiteSpace(s.LandlordPhone) ? "" : "ফোন: " + s.LandlordPhone,
        }.Where(x => x.Length > 0));
        if (landlord.Length > 0) body.Children.Add(Paper.Text(landlord, 12.5, align: TextAlignment.Center, brush: Paper.Grey));

        // Title and copy label
        var titleRow = new Grid { Margin = new Thickness(0, 10, 0, 6) };
        titleRow.Children.Add(new Border
        {
            BorderBrush = Paper.Ink, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4),
            Padding = new Thickness(14, 2, 14, 3), HorizontalAlignment = HorizontalAlignment.Center,
            Child = Paper.Text("ভাড়া আদায়ের রসিদ", 16, FontWeights.SemiBold),
        });
        titleRow.Children.Add(new TextBlock
        {
            Text = copyLabel, FontSize = 11, Foreground = Paper.Grey,
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
        });
        body.Children.Add(titleRow);

        var meta = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        meta.Children.Add(Paper.Text($"রসিদ নং: {Bangla.ReceiptNo(p.ReceiptNo)}", 13.5, FontWeights.SemiBold));
        meta.Children.Add(Paper.Text($"তারিখ: {Bangla.Date(p.PaidOn)}", 13.5, align: TextAlignment.Right));
        body.Children.Add(meta);

        // Details table
        var rows = new List<(string Label, string Value, bool Bold)>
        {
            ("ভাড়াটিয়ার নাম", t?.Name ?? p.TenantName, false),
            ("ফ্ল্যাট/ইউনিট", string.IsNullOrWhiteSpace(t?.Unit) ? "—" : t!.Unit, false),
            ("ভাড়ার মাস", Bangla.Month(p.Month), false),
            ("টাকার পরিমাণ", Bangla.Money(p.Amount), true),
            ("কথায়", $"{Bangla.Words(p.Amount)} টাকা মাত্র", false),
            ("পরিশোধের মাধ্যম", Labels.Method(p.Method), false),
        };
        if (dueThisMonth > 0) rows.Add(("এই মাসের বাকি", Bangla.Money(dueThisMonth), false));
        if (!string.IsNullOrWhiteSpace(p.Note)) rows.Add(("নোট", p.Note, false));

        var table = new Grid();
        table.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Paper.Mm(42)) });
        table.ColumnDefinitions.Add(new ColumnDefinition());
        for (var i = 0; i < rows.Count; i++)
        {
            table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var (label, value, bold) = rows[i];
            var l = new Border
            {
                BorderBrush = Paper.Line, BorderThickness = new Thickness(0, 0, 0, 0.6), Padding = new Thickness(0, 4, 8, 4),
                Child = Paper.Text(label, 13, brush: Paper.Grey),
            };
            var v = new Border
            {
                BorderBrush = Paper.Line, BorderThickness = new Thickness(0, 0, 0, 0.6), Padding = new Thickness(0, 4, 0, 4),
                Child = Paper.Text(value, bold ? 15.5 : 13.5, bold ? FontWeights.Bold : FontWeights.Normal),
            };
            Grid.SetRow(l, i);
            Grid.SetRow(v, i);
            Grid.SetColumn(v, 1);
            table.Children.Add(l);
            table.Children.Add(v);
        }
        body.Children.Add(table);

        // Signatures
        var signs = new Grid { Margin = new Thickness(0, 26, 0, 0) };
        signs.ColumnDefinitions.Add(new ColumnDefinition());
        signs.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Paper.Mm(30)) });
        signs.ColumnDefinitions.Add(new ColumnDefinition());
        var tenantSign = Paper.Signature("ভাড়াটিয়ার স্বাক্ষর");
        var landlordSign = Paper.Signature("বাড়িওয়ালার স্বাক্ষর");
        Grid.SetColumn(landlordSign, 2);
        signs.Children.Add(tenantSign);
        signs.Children.Add(landlordSign);
        body.Children.Add(signs);

        return new Border
        {
            Margin = new Thickness(Paper.Mm(12), Paper.Mm(9), Paper.Mm(12), Paper.Mm(7)),
            BorderBrush = Paper.Ink,
            BorderThickness = new Thickness(1.2),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(Paper.Mm(7), Paper.Mm(4), Paper.Mm(7), Paper.Mm(4)),
            Child = body,
        };
    }
}
