using System.Windows;
using Payroll.Wpf.ViewModels;

namespace Payroll.Wpf.Views;

public partial class MainWindow : Window
{
    private readonly ShellViewModel _viewModel;
    private bool _signingOut;

    public MainWindow(ShellViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.InitializeAsync();
    }

    /// <summary>Closes the shell after sign-out without ending the application.</summary>
    public void CloseWithoutShutdown()
    {
        _signingOut = true;
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _viewModel.Detach();
        if (!_signingOut)
        {
            Application.Current.Shutdown();
        }
    }
}
