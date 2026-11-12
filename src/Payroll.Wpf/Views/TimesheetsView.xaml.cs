using System.Windows.Controls;
using System.Windows.Input;
using Payroll.Wpf.ViewModels;

namespace Payroll.Wpf.Views;

public partial class TimesheetsView : UserControl
{
    public TimesheetsView()
    {
        InitializeComponent();
    }

    private void OnRowDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is TimesheetsViewModel vm && vm.OpenCommand.CanExecute(null))
        {
            vm.OpenCommand.Execute(null);
        }
    }
}
