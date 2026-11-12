using System.Windows;

namespace Payroll.Wpf.Views;

public partial class InputDialog : Window
{
    private readonly bool _required;

    public InputDialog(string title, string message, bool required)
    {
        InitializeComponent();
        Title = title;
        MessageLabel.Content = message;
        _required = required;
    }

    public string Value => ValueBox.Text.Trim();

    private void OnOk(object sender, RoutedEventArgs e)
    {
        if (_required && string.IsNullOrWhiteSpace(ValueBox.Text))
        {
            ErrorLabel.Visibility = Visibility.Visible;
            ValueBox.Focus();
            return;
        }

        DialogResult = true;
    }
}
