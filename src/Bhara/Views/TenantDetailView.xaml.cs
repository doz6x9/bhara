using System.Windows;
using System.Windows.Controls;
using Bhara.ViewModels;

namespace Bhara.Views;

public partial class TenantDetailView : UserControl
{
    public TenantDetailView() => InitializeComponent();

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && DataContext is TenantDetailViewModel vm)
            vm.DropFiles(files);
    }
}
