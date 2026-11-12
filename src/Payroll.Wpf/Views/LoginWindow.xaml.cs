using System.Windows;
using Payroll.Wpf.ViewModels;

namespace Payroll.Wpf.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel;

    public LoginWindow(LoginViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        viewModel.PasswordReset += (_, _) => PasswordBox.Clear();
    }

    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        // PasswordBox.Password is not a dependency property, so it is pushed to the view model here.
        _viewModel.Password = PasswordBox.Password;
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        if (!_viewModel.SignedIn)
        {
            Application.Current.Shutdown();
        }
    }
}
