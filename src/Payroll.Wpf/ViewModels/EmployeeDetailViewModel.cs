using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Payroll.Core.Domain;
using Payroll.Data.Services;
using Payroll.Wpf.Services;

namespace Payroll.Wpf.ViewModels;

public sealed partial class EmployeeDetailViewModel : ViewModelBase
{
    private readonly IEmployeeService _employees;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly ISessionService _session;
    private readonly IServiceProvider _services;

    public EmployeeDetailViewModel(
        IEmployeeService employees,
        INavigationService navigation,
        IDialogService dialogs,
        ISessionService session,
        IServiceProvider services)
    {
        _employees = employees;
        _navigation = navigation;
        _dialogs = dialogs;
        _session = session;
        _services = services;
    }

    public override string Title => Employee?.FullName ?? "Employee";

    public bool IsAdmin => _session.CurrentUser?.Role == UserRole.Admin;

    public bool IsOwnProfile => Employee is not null && _session.CurrentUser?.EmployeeId == Employee.Id;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(IsOwnProfile), nameof(PayDescription), nameof(RaiseLabel))]
    private Employee? _employee;

    public ObservableCollection<SalaryHistory> SalaryHistory { get; } = new();

    public ObservableCollection<EmployeeDeduction> Deductions { get; } = new();

    public ObservableCollection<Payslip> Payslips { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenPayslipCommand))]
    private Payslip? _selectedPayslip;

    public string PayDescription => Employee is null
        ? string.Empty
        : Employee.PayType == PayType.Salaried
            ? $"Salaried · {Employee.AnnualSalary:C0} per year"
            : $"Hourly · {Employee.HourlyRate:C2} per hour";

    public string RaiseLabel => Employee?.PayType == PayType.Hourly ? "New hourly rate" : "New annual salary";

    // Raise form
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Enter the new amount.")]
    [Range(typeof(decimal), "0.01", "10000000", ErrorMessage = "Amount must be greater than 0.", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    private decimal? _raiseAmount;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Effective date is required.")]
    private DateTime? _raiseDate = DateTime.Today;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Reason is required.")]
    [MaxLength(200)]
    private string _raiseReason = string.Empty;

    [ObservableProperty]
    private bool _isRaiseFormOpen;

    public override Task OnNavigatedToAsync(object? parameter) =>
        parameter is int id ? LoadAsync(id) : Task.CompletedTask;

    private Task LoadAsync(int id) => RunAsync(async () =>
    {
        Employee = await _employees.GetAsync(id);
        if (Employee is null)
        {
            ErrorMessage = "Employee not found.";
            return;
        }

        SalaryHistory.Clear();
        foreach (var h in Employee.SalaryHistory.OrderByDescending(h => h.EffectiveDate))
        {
            SalaryHistory.Add(h);
        }

        Deductions.Clear();
        foreach (var d in Employee.Deductions.OrderBy(d => d.DeductionType?.Name))
        {
            Deductions.Add(d);
        }

        Payslips.Clear();
        foreach (var p in await _employees.GetPayslipsAsync(id))
        {
            Payslips.Add(p);
        }
    });

    [RelayCommand]
    private void ToggleRaiseForm()
    {
        IsRaiseFormOpen = !IsRaiseFormOpen;
        RaiseAmount = null;
        RaiseReason = string.Empty;
        RaiseDate = DateTime.Today;
        ClearErrors();
    }

    [RelayCommand]
    private async Task SaveRaiseAsync()
    {
        if (Employee is null)
        {
            return;
        }

        ValidateAllProperties();
        if (HasErrors)
        {
            return;
        }

        var id = Employee.Id;
        var ok = await RunAsync(() => _employees.AddRaiseAsync(id, RaiseDate!.Value, RaiseAmount!.Value, RaiseReason));
        if (ok)
        {
            IsRaiseFormOpen = false;
            await LoadAsync(id);
        }
    }

    [RelayCommand]
    private async Task EditAsync()
    {
        if (Employee is null)
        {
            return;
        }

        var editor = _services.GetRequiredService<EmployeeEditViewModel>();
        await editor.InitializeAsync(Employee.Id);
        if (_dialogs.ShowEmployeeEditor(editor))
        {
            await LoadAsync(Employee.Id);
        }
    }

    [RelayCommand(CanExecute = nameof(CanOpenPayslip))]
    private Task OpenPayslipAsync() =>
        SelectedPayslip is null
            ? Task.CompletedTask
            : _navigation.NavigateToAsync<PayslipViewModel>(SelectedPayslip.Id);

    private bool CanOpenPayslip() => SelectedPayslip is not null;

    [RelayCommand]
    private Task BackAsync() => _navigation.GoBackAsync();

    public bool CanGoBack => _navigation.CanGoBack;
}
