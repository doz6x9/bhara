using System.Windows;
using System.Windows.Controls;
using Bhara.Core;
using Bhara.Core.Documents;

namespace Bhara;

/// <summary>A small dialog asking which kind of document the picked files are.</summary>
public static class DocumentTypeDialog
{
    public static DocumentType? Pick(int fileCount)
    {
        var window = new Window
        {
            Title = "কাগজের ধরন",
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current.MainWindow,
            FontFamily = (System.Windows.Media.FontFamily)Application.Current.FindResource("AppFont"),
            FontSize = 15,
            ShowInTaskbar = false,
        };
        window.SetResourceReference(Window.ForegroundProperty, "TextBrush");
        Backdrop.Apply(window);

        var panel = new StackPanel { Margin = new Thickness(24), MinWidth = 340 };
        panel.Children.Add(new TextBlock
        {
            Text = $"{Bangla.ToBanglaDigits(fileCount)}টি ফাইল কী ধরনের কাগজ?",
            FontSize = 17,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 12),
        });

        var buttons = new List<(RadioButton Button, DocumentType Type)>();
        foreach (var (type, label, _) in DocumentTypes.All)
        {
            var rb = new RadioButton { Content = label, GroupName = "type", IsChecked = buttons.Count == 0 };
            buttons.Add((rb, type));
            panel.Children.Add(rb);
        }

        DocumentType? result = null;
        var ok = new Button { Content = "ঠিক আছে", IsDefault = true, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(20, 6, 20, 6) };
        var cancel = new Button { Content = "বাতিল", IsCancel = true, Style = (Style)Application.Current.FindResource("SecondaryButton") };
        ok.Click += (_, _) =>
        {
            result = buttons.First(b => b.Button.IsChecked == true).Type;
            window.DialogResult = true;
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 18, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(ok);
        row.Children.Add(cancel);
        panel.Children.Add(row);

        window.Content = panel;
        return window.ShowDialog() == true ? result : null;
    }
}
