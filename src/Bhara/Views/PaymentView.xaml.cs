using System.Windows.Controls;
using System.Windows.Input;
using Bhara.ViewModels;

namespace Bhara.Views;

public partial class PaymentView : UserControl
{
    public PaymentView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            AmountBox.Focus();
            AmountBox.SelectAll();
        };
    }

    /// <summary>Once the landlord types an amount, changing the month no longer overwrites it.</summary>
    private void OnAmountTyped(object sender, TextCompositionEventArgs e)
    {
        if (DataContext is PaymentViewModel vm) vm.MarkAmountTyped();
    }
}
