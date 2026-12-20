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
            if (DataContext is MainViewModel vm)
                vm.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(MainViewModel.CurrentPage)) PageScroller.ScrollToTop();
                };
        };
    }

    /// <summary>Asks before closing when a form has typed but unsaved changes.</summary>
    protected override void OnClosing(CancelEventArgs e)
    {
        if (DataContext is MainViewModel vm && !vm.ConfirmLeave("সংরক্ষণ না করে বন্ধ করবেন?"))
            e.Cancel = true;
        base.OnClosing(e);
    }
}
