using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Payroll.Data.Services;
using Payroll.Wpf.Services;

namespace Payroll.Wpf.ViewModels;

public sealed partial class LoginViewModel : ViewModelBase
{
    private readonly IAuthService _auth;
    private readonly ISessionService _session;
    private readonly IWindowService _windows;

    public LoginViewModel(IAuthService auth, ISessionService session, IWindowService windows)
    {
        _auth = auth;
        _session = session;
        _windows = windows;
    }

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    private string _email = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Password is required.")]
    private string _password = string.Empty;

    public override string Title => "Sign in";

    public bool SignedIn { get; private set; }

    [RelayCommand]
    private async Task SignInAsync()
    {
        ValidateAllProperties();
        if (HasErrors)
        {
            ErrorMessage = string.Join(" ", GetErrors().Select(e => e.ErrorMessage).Distinct());
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _auth.SignInAsync(Email, Password);
            if (!result.Succeeded)
            {
                ErrorMessage = result.Error;
                Password = string.Empty;
                PasswordReset?.Invoke(this, EventArgs.Empty);
                return;
            }

            _session.Start(result.User!);
            SignedIn = true;
            _windows.ShowMain();
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Raised when the password box should be cleared (PasswordBox is not bindable).</summary>
    public event EventHandler? PasswordReset;
}
