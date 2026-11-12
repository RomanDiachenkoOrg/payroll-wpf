using CommunityToolkit.Mvvm.ComponentModel;
using Payroll.Core.Common;

namespace Payroll.Wpf.ViewModels;

/// <summary>
/// Base class for page and dialog view models. Derives from ObservableValidator so
/// forms can use data annotations with INotifyDataErrorInfo.
/// </summary>
public abstract partial class ViewModelBase : ObservableValidator
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    public virtual string Title => string.Empty;

    /// <summary>Called by the navigation service after the view model is shown.</summary>
    public virtual Task OnNavigatedToAsync(object? parameter) => Task.CompletedTask;

    /// <summary>
    /// Runs an operation with a busy flag. Business rule violations are shown in
    /// <see cref="ErrorMessage"/> (or passed to <paramref name="onError"/>); anything else bubbles up.
    /// </summary>
    protected async Task<bool> RunAsync(Func<Task> action, Action<string>? onError = null)
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await action();
            return true;
        }
        catch (DomainException ex)
        {
            if (onError is not null)
            {
                onError(ex.Message);
            }
            else
            {
                ErrorMessage = ex.Message;
            }

            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
