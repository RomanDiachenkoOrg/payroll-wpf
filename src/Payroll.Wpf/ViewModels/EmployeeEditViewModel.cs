using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Payroll.Core.Common;
using Payroll.Core.Domain;
using Payroll.Data.Services;

namespace Payroll.Wpf.ViewModels;

/// <summary>
/// Create / edit employee dialog. Field validation uses data annotations through
/// ObservableValidator (INotifyDataErrorInfo); uniqueness is checked against the database on save.
/// </summary>
public sealed partial class EmployeeEditViewModel : ViewModelBase
{
    private readonly IEmployeeService _employees;
    private readonly IDepartmentService _departments;
    private int? _employeeId;
    private bool _emailInUse;

    public EmployeeEditViewModel(IEmployeeService employees, IDepartmentService departments)
    {
        _employees = employees;
        _departments = departments;
    }

    public event EventHandler<bool>? CloseRequested;

    public bool IsNew => _employeeId is null;

    public override string Title => IsNew ? "New employee" : "Edit employee";

    public IReadOnlyList<DepartmentSummary> Departments { get; private set; } = Array.Empty<DepartmentSummary>();

    public IReadOnlyList<PayType> PayTypes { get; } = Enum.GetValues<PayType>();

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "First name is required.")]
    [MaxLength(100)]
    private string _firstName = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Last name is required.")]
    [MaxLength(100)]
    private string _lastName = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Email is required.")]
    [CustomValidation(typeof(EmployeeEditViewModel), nameof(ValidateEmail))]
    private string _email = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    private string? _phone;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Job title is required.")]
    private string _jobTitle = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Select a department.")]
    private DepartmentSummary? _department;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Hire date is required.")]
    [CustomValidation(typeof(EmployeeEditViewModel), nameof(ValidateHireDate))]
    private DateTime? _hireDate = DateTime.Today;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSalaried), nameof(IsHourly))]
    private PayType _payType = PayType.Salaried;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(EmployeeEditViewModel), nameof(ValidateAnnualSalary))]
    private decimal? _annualSalary;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(EmployeeEditViewModel), nameof(ValidateHourlyRate))]
    private decimal? _hourlyRate;

    [ObservableProperty]
    private bool _pensionOptIn;

    public bool IsSalaried => PayType == PayType.Salaried;

    public bool IsHourly => PayType == PayType.Hourly;

    public async Task InitializeAsync(int? employeeId)
    {
        _employeeId = employeeId;
        Departments = await _departments.GetAllAsync();
        OnPropertyChanged(nameof(Departments));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(IsNew));

        if (employeeId is { } id && await _employees.GetAsync(id) is { } employee)
        {
            FirstName = employee.FirstName;
            LastName = employee.LastName;
            Email = employee.Email;
            Phone = employee.Phone;
            JobTitle = employee.JobTitle;
            Department = Departments.FirstOrDefault(d => d.Id == employee.DepartmentId);
            HireDate = employee.HireDate;
            PayType = employee.PayType;
            AnnualSalary = employee.AnnualSalary;
            HourlyRate = employee.HourlyRate;
            PensionOptIn = employee.PensionOptIn;
        }

        ClearErrors();
    }

    partial void OnPayTypeChanged(PayType value)
    {
        ValidateProperty(AnnualSalary, nameof(AnnualSalary));
        ValidateProperty(HourlyRate, nameof(HourlyRate));
    }

    partial void OnEmailChanged(string value) => _emailInUse = false;

    [RelayCommand]
    private async Task SaveAsync()
    {
        _emailInUse = await _employees.IsEmailInUseAsync(Email, _employeeId);
        ValidateAllProperties();
        if (HasErrors)
        {
            ErrorMessage = "Please correct the highlighted fields.";
            return;
        }

        var model = new EmployeeEditModel
        {
            FirstName = FirstName,
            LastName = LastName,
            Email = Email,
            Phone = Phone,
            JobTitle = JobTitle,
            DepartmentId = Department!.Id,
            HireDate = HireDate!.Value,
            PayType = PayType,
            AnnualSalary = AnnualSalary,
            HourlyRate = HourlyRate,
            PensionOptIn = PensionOptIn
        };

        var ok = await RunAsync(async () =>
        {
            if (_employeeId is { } id)
            {
                await _employees.UpdateAsync(id, model);
            }
            else
            {
                await _employees.CreateAsync(model);
            }
        });

        if (ok)
        {
            CloseRequested?.Invoke(this, true);
        }
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);

    public static ValidationResult? ValidateEmail(string? value, ValidationContext context)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return ValidationResult.Success;
        }

        if (!EmailAddress.IsValid(value))
        {
            return new ValidationResult("Enter a valid email address.");
        }

        var vm = (EmployeeEditViewModel)context.ObjectInstance;
        return vm._emailInUse
            ? new ValidationResult("This email is already used by another employee.")
            : ValidationResult.Success;
    }

    public static ValidationResult? ValidateHireDate(DateTime? value, ValidationContext context)
    {
        if (value is { } date && date.Date > DateTime.Today)
        {
            return new ValidationResult("Hire date cannot be in the future.");
        }

        return ValidationResult.Success;
    }

    public static ValidationResult? ValidateAnnualSalary(decimal? value, ValidationContext context)
    {
        var vm = (EmployeeEditViewModel)context.ObjectInstance;
        if (vm.PayType == PayType.Salaried && (value is null || value <= 0))
        {
            return new ValidationResult("Annual salary must be greater than 0.");
        }

        return ValidationResult.Success;
    }

    public static ValidationResult? ValidateHourlyRate(decimal? value, ValidationContext context)
    {
        var vm = (EmployeeEditViewModel)context.ObjectInstance;
        if (vm.PayType == PayType.Hourly && (value is null || value <= 0))
        {
            return new ValidationResult("Hourly rate must be greater than 0.");
        }

        return ValidationResult.Success;
    }
}
