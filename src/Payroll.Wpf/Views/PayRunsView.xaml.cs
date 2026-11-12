using System.Windows.Controls;
using System.Windows.Input;
using Payroll.Wpf.ViewModels;

namespace Payroll.Wpf.Views;

public partial class PayRunsView : UserControl
{
    public PayRunsView()
    {
        InitializeComponent();
    }

    private void OnRowDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is PayRunsViewModel vm && vm.OpenCommand.CanExecute(null))
        {
            vm.OpenCommand.Execute(null);
        }
    }
}
