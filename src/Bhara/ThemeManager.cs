using System.Windows;
using Microsoft.Win32;

namespace Bhara;

/// <summary>
/// Follows Windows' own light/dark app setting (Settings → Personalisation → Colours → app mode).
/// Swaps Colors.Light.xaml / Colors.Dark.xaml at run time, so a change in Windows shows up immediately.
/// </summary>
public static class ThemeManager
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public static bool IsDark { get; private set; }

    /// <summary>Raised after the colours were swapped.</summary>
    public static event Action? Changed;

    /// <summary>Applies the current Windows setting. Call once at start-up, before any window is shown.</summary>
    public static void Init() => Apply(ReadWindowsIsDark(), force: true);

    /// <summary>Called when Windows reports a settings change; switches only if light/dark actually changed.</summary>
    public static void Refresh()
    {
        var dark = ReadWindowsIsDark();
        if (dark != IsDark) Apply(dark, force: false);
    }

    /// <summary>
    /// True when Windows apps should use dark mode. BHARA_THEME=dark|light overrides it
    /// (used for testing and screenshots, never needed by the landlord).
    /// </summary>
    public static bool ReadWindowsIsDark()
    {
        var overrideValue = Environment.GetEnvironmentVariable("BHARA_THEME");
        if (string.Equals(overrideValue, "dark", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(overrideValue, "light", StringComparison.OrdinalIgnoreCase)) return false;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch
        {
            return false;
        }
    }

    private static void Apply(bool dark, bool force)
    {
        if (!force && dark == IsDark) return;
        IsDark = dark;

        var colours = new ResourceDictionary
        {
            Source = new Uri(dark ? "Resources/Colors.Dark.xaml" : "Resources/Colors.Light.xaml", UriKind.Relative),
        };
        var merged = Application.Current.Resources.MergedDictionaries;
        if (merged.Count > 0) merged[0] = colours;
        else merged.Insert(0, colours);

        foreach (Window w in Application.Current.Windows) Backdrop.Apply(w);
        Changed?.Invoke();
    }
}
