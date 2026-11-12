using Microsoft.Extensions.DependencyInjection;
using Payroll.Wpf.ViewModels;

namespace Payroll.Wpf.Services;

public interface INavigationService
{
    ViewModelBase? Current { get; }

    bool CanGoBack { get; }

    event EventHandler? CurrentChanged;

    Task NavigateToAsync<TViewModel>(object? parameter = null, bool clearHistory = false)
        where TViewModel : ViewModelBase;

    Task GoBackAsync();

    void Reset();
}

/// <summary>
/// Resolves page view models from the container and keeps a simple back stack.
/// Views are selected through implicit DataTemplates (see Views/ViewTemplates.xaml).
/// </summary>
public sealed class NavigationService : INavigationService
{
    private readonly IServiceProvider _services;
    private readonly Stack<(Type Type, object? Parameter)> _history = new();
    private (Type Type, object? Parameter)? _currentEntry;

    public NavigationService(IServiceProvider services)
    {
        _services = services;
    }

    public ViewModelBase? Current { get; private set; }

    public bool CanGoBack => _history.Count > 0;

    public event EventHandler? CurrentChanged;

    public Task NavigateToAsync<TViewModel>(object? parameter = null, bool clearHistory = false)
        where TViewModel : ViewModelBase
    {
        if (clearHistory)
        {
            _history.Clear();
        }
        else if (_currentEntry is { } entry)
        {
            _history.Push(entry);
        }

        return ShowAsync(typeof(TViewModel), parameter);
    }

    public Task GoBackAsync()
    {
        if (_history.Count == 0)
        {
            return Task.CompletedTask;
        }

        var (type, parameter) = _history.Pop();
        return ShowAsync(type, parameter);
    }

    public void Reset()
    {
        _history.Clear();
        _currentEntry = null;
        Current = null;
        CurrentChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task ShowAsync(Type type, object? parameter)
    {
        var viewModel = (ViewModelBase)_services.GetRequiredService(type);
        _currentEntry = (type, parameter);
        Current = viewModel;
        CurrentChanged?.Invoke(this, EventArgs.Empty);

        await viewModel.OnNavigatedToAsync(parameter);
    }
}
