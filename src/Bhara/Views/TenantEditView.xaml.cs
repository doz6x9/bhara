using System.Windows.Controls;

namespace Bhara.Views;

public partial class TenantEditView : UserControl
{
    public TenantEditView()
    {
        InitializeComponent();
        Loaded += (_, _) => FirstBox.Focus();
    }
}
