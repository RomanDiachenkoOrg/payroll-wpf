using System.Windows;
using Microsoft.Win32;
using Payroll.Wpf.ViewModels;
using Payroll.Wpf.Views;

namespace Payroll.Wpf.Services;

public interface IDialogService
{
    bool Confirm(string message, string title = "Please confirm");

    void ShowError(string message, string title = "Something went wrong");

    void ShowInfo(string message, string title = "Acme Payroll");

    /// <summary>Asks the user for a line of text. Returns null when cancelled.</summary>
    string? Prompt(string title, string message, bool required = true);

    bool ShowEmployeeEditor(EmployeeEditViewModel viewModel);

    /// <summary>Shows a save dialog; returns the selected path or null.</summary>
    string? AskSavePath(string defaultFileName, string filter = "CSV files (*.csv)|*.csv");
}

public sealed class DialogService : IDialogService
{
    public bool Confirm(string message, string title = "Please confirm") =>
        MessageBox.Show(Owner(), message, title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)
        == MessageBoxResult.Yes;

    public void ShowError(string message, string title = "Something went wrong") =>
        MessageBox.Show(Owner(), message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public void ShowInfo(string message, string title = "Acme Payroll") =>
        MessageBox.Show(Owner(), message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public string? Prompt(string title, string message, bool required = true)
    {
        var dialog = new InputDialog(title, message, required) { Owner = Owner() };
        return dialog.ShowDialog() == true ? dialog.Value : null;
    }

    public bool ShowEmployeeEditor(EmployeeEditViewModel viewModel)
    {
        var window = new EmployeeEditWindow { DataContext = viewModel, Owner = Owner() };
        viewModel.CloseRequested += (_, result) =>
        {
            if (window.IsVisible)
            {
                window.DialogResult = result;
            }
        };
        return window.ShowDialog() == true;
    }

    public string? AskSavePath(string defaultFileName, string filter = "CSV files (*.csv)|*.csv")
    {
        var dialog = new SaveFileDialog
        {
            FileName = defaultFileName,
            Filter = filter,
            AddExtension = true,
            OverwritePrompt = true
        };

        return dialog.ShowDialog(Owner()) == true ? dialog.FileName : null;
    }

    private static Window Owner() =>
        Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
        ?? Application.Current.MainWindow
        ?? Application.Current.Windows.OfType<Window>().First();
}
