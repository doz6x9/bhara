using System.Diagnostics;
using System.Windows;

namespace Bhara;

/// <summary>Message boxes in Bangla, owned by the main window.</summary>
public static class Dialogs
{
    private const string Title = "ভাড়ার হিসাব";

    private static Window? Owner =>
        Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? Application.Current?.MainWindow;

    public static void Info(string message) => Show(message, MessageBoxButton.OK, MessageBoxImage.Information);

    public static void Error(string message) => Show(message, MessageBoxButton.OK, MessageBoxImage.Warning);

    public static bool Confirm(string message) =>
        Show(message, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    private static MessageBoxResult Show(string message, MessageBoxButton buttons, MessageBoxImage image)
    {
        var owner = Owner;
        return owner is { IsLoaded: true }
            ? MessageBox.Show(owner, message, Title, buttons, image)
            : MessageBox.Show(message, Title, buttons, image);
    }

    /// <summary>Opens a file in its default Windows program, or a folder in Explorer.</summary>
    public static void OpenInShell(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Core.Log.Error($"Could not open {path}", ex);
            Error("ফাইল বা ফোল্ডারটি খোলা গেল না।\n" + path);
        }
    }
}
