using System.Windows.Controls;
using System.Windows.Input;
using Payroll.Wpf.ViewModels;

namespace Payroll.Wpf.Views;

public partial class PayRunDetailView : UserControl
{
    public PayRunDetailView()
    {
        InitializeComponent();
    }

    private void OnRowDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is PayRunDetailViewModel vm && vm.OpenPayslipCommand.CanExecute(null))
        {
            vm.OpenPayslipCommand.Execute(null);
        }
    }
}
