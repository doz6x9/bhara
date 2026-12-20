using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;

namespace Bhara;

/// <summary>
/// Windows 11 "Mica": the frosted, wallpaper-tinted glass behind File Explorer.
/// On Windows 10 (no Mica) the window gets a plain soft colour instead. Also tells Windows
/// whether the window frame should be dark.
/// </summary>
public static class Backdrop
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaSystemBackdropType = 38;
    private const int BackdropMica = 2;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaBorderColor = 34;
    private const int DwmColorNone = unchecked((int)0xFFFFFFFE);
    private const int DwmColorDefault = unchecked((int)0xFFFFFFFF);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins { public int Left, Right, Top, Bottom; }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

    private const int GwlStyle = -16;
    private const int WsSysMenu = 0x00080000;

    /// <summary>Mica needs Windows 11 22H2 (build 22621) or later.</summary>
    public static bool MicaSupported => Environment.OSVersion.Version.Build >= 22621;

    /// <summary>Set on windows that should show Mica (the main window). Others only get the dark/light frame.</summary>
    public static readonly DependencyProperty UseMicaProperty =
        DependencyProperty.RegisterAttached("UseMica", typeof(bool), typeof(Backdrop), new PropertyMetadata(false));

    public static void SetUseMica(Window w, bool value) => w.SetValue(UseMicaProperty, value);
    public static bool GetUseMica(Window w) => (bool)w.GetValue(UseMicaProperty);

    /// <summary>Applies the frame colour and, where wanted and possible, Mica. Safe to call repeatedly.</summary>
    public static void Apply(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
        {
            window.SourceInitialized -= OnSourceInitialized;
            window.SourceInitialized += OnSourceInitialized;
            return;
        }

        try
        {
            var dark = ThemeManager.IsDark ? 1 : 0;
            DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));

            if (GetUseMica(window) && MicaSupported)
            {
                if (WindowChrome.GetWindowChrome(window) is { } chrome) chrome.GlassFrameThickness = new Thickness(-1);
                var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
                DwmExtendFrameIntoClientArea(hwnd, ref margins);
                if (HwndSource.FromHwnd(hwnd)?.CompositionTarget is { } target) target.BackgroundColor = Colors.Transparent;
                window.Background = Brushes.Transparent;
                // Don't let Windows paint its accent colour (e.g. "show accent colour on title bars") behind our own title row.
                var none = DwmColorNone;
                DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref none, sizeof(int));
                var border = DwmColorDefault;
                DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref border, sizeof(int));
                // With the glass extended over the whole window Windows would also draw its own
                // minimise/maximise/close buttons under ours; the app draws its own, so hide Windows' copies.
                SetWindowLong(hwnd, GwlStyle, GetWindowLong(hwnd, GwlStyle) & ~WsSysMenu);
                var mica = BackdropMica;
                DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType, ref mica, sizeof(int));
            }
            else
            {
                window.SetResourceReference(Control.BackgroundProperty, "WindowFallbackBrush");
            }
        }
        catch (Exception ex)
        {
            Core.Log.Warn("Backdrop: " + ex.Message);
            window.SetResourceReference(Control.BackgroundProperty, "WindowFallbackBrush");
        }
    }

    private static void OnSourceInitialized(object? sender, EventArgs e)
    {
        if (sender is Window w)
        {
            w.SourceInitialized -= OnSourceInitialized;
            Apply(w);
        }
    }
}
