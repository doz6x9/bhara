using System.ComponentModel;
using System.Windows;
using Bhara.ViewModels;

namespace Bhara;

public partial class MainWindow : Window
{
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
    }

    /// <summary>
    /// With our own title bar, a maximised window would spill a few pixels past the screen edge,
    /// so pad it by the resize border while maximised.
    /// </summary>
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
