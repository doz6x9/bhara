using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Bhara.ViewModels;

namespace Bhara;

public partial class MainWindow : Window
{
    private const int WmSettingChange = 0x001A;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is not MainViewModel vm) return;
            vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.CurrentPage)) PageScroller.ScrollToTop();
            };
            vm.FocusSearchRequested += () =>
            {
                SearchBox.Focus();
                SearchBox.SelectAll();
            };
        };
        StateChanged += (_, _) => UpdateMaximized();
        SourceInitialized += (_, _) => HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(WndProc);
    }

    /// <summary>Windows broadcasts WM_SETTINGCHANGE "ImmersiveColorSet" when light/dark mode is switched.</summary>
    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmSettingChange && lParam != IntPtr.Zero && Marshal.PtrToStringUni(lParam) == "ImmersiveColorSet")
            Dispatcher.BeginInvoke(ThemeManager.Refresh);
        return IntPtr.Zero;
    }

    /// <summary>With our own title bar a maximised window would spill past the screen edge, so pad it while maximised.</summary>
    private void UpdateMaximized()
    {
        var max = WindowState == WindowState.Maximized;
        Root.Margin = max ? new Thickness(7) : new Thickness(0);
        MaxButton.Content = max ? "" : "";
        MaxButton.ToolTip = max ? "আগের আকারে" : "বড় করুন";
    }

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximize(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    /// <summary>Asks before closing when a form has typed but unsaved changes.</summary>
    protected override void OnClosing(CancelEventArgs e)
    {
        if (DataContext is MainViewModel vm && !vm.ConfirmLeave("সংরক্ষণ না করে বন্ধ করবেন?"))
            e.Cancel = true;
        base.OnClosing(e);
    }
}
