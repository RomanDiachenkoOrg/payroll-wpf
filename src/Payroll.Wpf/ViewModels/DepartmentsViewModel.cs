using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Payroll.Data.Services;
using Payroll.Wpf.Services;

namespace Payroll.Wpf.ViewModels;

public sealed partial class DepartmentsViewModel : ViewModelBase
{
    private readonly IDepartmentService _departments;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;
    private int? _editingId;

    public DepartmentsViewModel(IDepartmentService departments, IDialogService dialogs, INavigationService navigation)
    {
        _departments = departments;
        _dialogs = dialogs;
        _navigation = navigation;
    }

    public override string Title => "Departments";

    public ObservableCollection<DepartmentSummary> Departments { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(DeleteCommand), nameof(ShowEmployeesCommand))]
    private DepartmentSummary? _selectedDepartment;

    [ObservableProperty]
    private bool _isEditorOpen;

    [ObservableProperty]
    private string _editorTitle = "New department";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(100)]
    private string _name = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Code is required.")]
    [MaxLength(10, ErrorMessage = "At most 10 characters.")]
    private string _code = string.Empty;

    [ObservableProperty]
    [MaxLength(20)]
    private string? _costCenter;

    public override Task OnNavigatedToAsync(object? parameter) => LoadAsync();

    private Task LoadAsync() => RunAsync(async () =>
    {
        Departments.Clear();
        foreach (var d in await _departments.GetAllAsync())
        {
            Departments.Add(d);
        }
    });

    [RelayCommand]
    private void New()
    {
        _editingId = null;
        EditorTitle = "New department";
        Name = string.Empty;
        Code = string.Empty;
        CostCenter = null;
        ClearErrors();
        IsEditorOpen = true;
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Edit()
    {
        var d = SelectedDepartment!;
        _editingId = d.Id;
        EditorTitle = $"Edit {d.Name}";
        Name = d.Name;
        Code = d.Code;
        CostCenter = d.CostCenter;
        ClearErrors();
        IsEditorOpen = true;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ValidateAllProperties();
        if (HasErrors)
        {
            return;
        }

        var ok = await RunAsync(async () =>
        {
            if (_editingId is { } id)
            {
                await _departments.UpdateAsync(id, Name, Code, CostCenter);
            }
            else
            {
                await _departments.CreateAsync(Name, Code, CostCenter);
            }
        });

        if (ok)
        {
            IsEditorOpen = false;
            await LoadAsync();
        }
    }

    [RelayCommand]
    private void CancelEdit()
    {
        IsEditorOpen = false;
        ErrorMessage = null;
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task DeleteAsync()
    {
        var d = SelectedDepartment!;
        if (!_dialogs.Confirm($"Delete the department '{d.Name}'?", "Delete department"))
        {
            return;
        }

        if (await RunAsync(() => _departments.DeleteAsync(d.Id), m => _dialogs.ShowError(m, "Cannot delete department")))
        {
            await LoadAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private Task ShowEmployeesAsync() => _navigation.NavigateToAsync<EmployeesViewModel>(SelectedDepartment!.Id);

    private bool HasSelection() => SelectedDepartment is not null;
}
