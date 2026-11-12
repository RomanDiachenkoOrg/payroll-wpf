using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Payroll.Core.Domain;
using Payroll.Data.Services;
using Payroll.Wpf.Services;

namespace Payroll.Wpf.ViewModels;

public sealed record FilterOption<T>(T? Value, string Name)
{
    public override string ToString() => Name;
}

public sealed partial class EmployeesViewModel : ViewModelBase
{
    private readonly IEmployeeService _employees;
    private readonly IDepartmentService _departments;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly ISessionService _session;
    private readonly IServiceProvider _services;
    private bool _loading;

    public EmployeesViewModel(
        IEmployeeService employees,
        IDepartmentService departments,
        INavigationService navigation,
        IDialogService dialogs,
        ISessionService session,
        IServiceProvider services)
    {
        _employees = employees;
        _departments = departments;
        _navigation = navigation;
        _dialogs = dialogs;
        _session = session;
        _services = services;
    }

    public override string Title => "Employees";

    public bool IsAdmin => _session.CurrentUser?.Role == UserRole.Admin;

    public ObservableCollection<EmployeeListItem> Employees { get; } = new();

    public ObservableCollection<FilterOption<int?>> DepartmentOptions { get; } = new();

    public IReadOnlyList<FilterOption<EmployeeStatus?>> StatusOptions { get; } = new[]
    {
        new FilterOption<EmployeeStatus?>(null, "All statuses"),
        new FilterOption<EmployeeStatus?>(EmployeeStatus.Active, "Active"),
        new FilterOption<EmployeeStatus?>(EmployeeStatus.Inactive, "Inactive")
    };

    public IReadOnlyList<int> PageSizeOptions { get; } = new[] { 10, 25, 50 };

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private FilterOption<int?>? _selectedDepartment;

    [ObservableProperty]
    private FilterOption<EmployeeStatus?>? _selectedStatus;

    [ObservableProperty]
    private int _pageSize = 10;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageInfo))]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand), nameof(PreviousPageCommand))]
    private int _currentPage = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageInfo))]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand))]
    private int _totalPages = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageInfo))]
    private int _totalCount;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(DeactivateCommand), nameof(OpenCommand))]
    private EmployeeListItem? _selectedEmployee;

    [ObservableProperty]
    private string _sortBy = EmployeeSortFields.Name;

    [ObservableProperty]
    private bool _sortDescending;

    public string PageInfo => $"Page {CurrentPage} of {TotalPages}  ·  {TotalCount} employee(s)";

    public override async Task OnNavigatedToAsync(object? parameter)
    {
        _loading = true;
        try
        {
            DepartmentOptions.Clear();
            DepartmentOptions.Add(new FilterOption<int?>(null, "All departments"));
            foreach (var d in await _departments.GetAllAsync())
            {
                DepartmentOptions.Add(new FilterOption<int?>(d.Id, d.Name));
            }

            SelectedDepartment = DepartmentOptions[0];
            SelectedStatus = StatusOptions[0];

            if (parameter is int departmentId)
            {
                SelectedDepartment = DepartmentOptions.FirstOrDefault(o => o.Value == departmentId) ?? SelectedDepartment;
            }
        }
        finally
        {
            _loading = false;
        }

        await LoadAsync();
    }

    partial void OnSelectedDepartmentChanged(FilterOption<int?>? value) => ReloadFromFirstPage();

    partial void OnSelectedStatusChanged(FilterOption<EmployeeStatus?>? value) => ReloadFromFirstPage();

    partial void OnPageSizeChanged(int value) => ReloadFromFirstPage();

    private void ReloadFromFirstPage()
    {
        if (_loading)
        {
            return;
        }

        CurrentPage = 1;
        _ = LoadAsync();
    }

    [RelayCommand]
    private Task SearchAsync()
    {
        CurrentPage = 1;
        return LoadAsync();
    }

    [RelayCommand]
    private Task ClearFiltersAsync()
    {
        _loading = true;
        SearchText = string.Empty;
        SelectedDepartment = DepartmentOptions.FirstOrDefault();
        SelectedStatus = StatusOptions[0];
        _loading = false;
        CurrentPage = 1;
        return LoadAsync();
    }

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private Task NextPageAsync()
    {
        CurrentPage++;
        return LoadAsync();
    }

    private bool CanGoNext() => CurrentPage < TotalPages;

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private Task PreviousPageAsync()
    {
        CurrentPage--;
        return LoadAsync();
    }

    private bool CanGoPrevious() => CurrentPage > 1;

    /// <summary>Called from the grid's Sorting event; toggles direction when the same column is clicked again.</summary>
    public Task SortAsync(string member)
    {
        if (SortBy == member)
        {
            SortDescending = !SortDescending;
        }
        else
        {
            SortBy = member;
            SortDescending = false;
        }

        CurrentPage = 1;
        return LoadAsync();
    }

    private Task LoadAsync() => RunAsync(async () =>
    {
        var result = await _employees.SearchAsync(new EmployeeQuery
        {
            Search = SearchText,
            DepartmentId = SelectedDepartment?.Value,
            Status = SelectedStatus?.Value,
            SortBy = SortBy,
            Descending = SortDescending,
            Page = CurrentPage,
            PageSize = PageSize
        });

        Employees.Clear();
        foreach (var item in result.Items)
        {
            Employees.Add(item);
        }

        TotalCount = result.TotalCount;
        TotalPages = Math.Max(1, result.TotalCount / PageSize);
    });

    [RelayCommand]
    private async Task NewAsync()
    {
        var editor = _services.GetRequiredService<EmployeeEditViewModel>();
        await editor.InitializeAsync(null);
        if (_dialogs.ShowEmployeeEditor(editor))
        {
            await LoadAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task EditAsync()
    {
        if (SelectedEmployee is null)
        {
            return;
        }

        var editor = _services.GetRequiredService<EmployeeEditViewModel>();
        await editor.InitializeAsync(SelectedEmployee.Id);
        if (_dialogs.ShowEmployeeEditor(editor))
        {
            await LoadAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(CanDeactivate))]
    private async Task DeactivateAsync()
    {
        var employee = SelectedEmployee;
        if (employee is null)
        {
            return;
        }

        if (!_dialogs.Confirm(
                $"Deactivate {employee.FullName}? They will no longer be included in new pay runs.",
                "Deactivate employee"))
        {
            return;
        }

        var ok = await RunAsync(() => _employees.DeactivateAsync(employee.Id), message => _dialogs.ShowError(message));
        if (ok)
        {
            await LoadAsync();
        }
    }

    private bool CanDeactivate() => SelectedEmployee is { Status: EmployeeStatus.Active };

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private Task OpenAsync() =>
        SelectedEmployee is null
            ? Task.CompletedTask
            : _navigation.NavigateToAsync<EmployeeDetailViewModel>(SelectedEmployee.Id);

    private bool HasSelection() => SelectedEmployee is not null;
}
