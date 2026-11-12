using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Input;
using Payroll.Wpf.ViewModels;

namespace Payroll.Wpf.Views;

public partial class EmployeesView : UserControl
{
    public EmployeesView()
    {
        InitializeComponent();
    }

    private EmployeesViewModel? ViewModel => DataContext as EmployeesViewModel;

    // Sorting is done by the service (the list is paged), so the grid only reports the column.
    private async void OnSorting(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        if (ViewModel is null || string.IsNullOrEmpty(e.Column.SortMemberPath))
        {
            return;
        }

        var direction = e.Column.SortDirection == ListSortDirection.Ascending
            ? ListSortDirection.Descending
            : ListSortDirection.Ascending;

        foreach (var column in EmployeesGrid.Columns)
        {
            column.SortDirection = null;
        }

        e.Column.SortDirection = direction;
        await ViewModel.SortAsync(e.Column.SortMemberPath);
    }

    private void OnRowDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel?.OpenCommand.CanExecute(null) == true)
        {
            ViewModel.OpenCommand.Execute(null);
        }
    }
}
