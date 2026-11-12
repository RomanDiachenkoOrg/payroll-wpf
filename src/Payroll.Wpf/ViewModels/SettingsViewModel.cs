using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Payroll.Core.Domain;
using Payroll.Data.Services;
using Payroll.Wpf.Services;

namespace Payroll.Wpf.ViewModels;

public sealed partial class TaxBracketRow : ObservableObject
{
    [ObservableProperty]
    private decimal _lowerBound;

    [ObservableProperty]
    private decimal? _upperBound;

    [ObservableProperty]
    private decimal _rate;
}

public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly ISettingsService _settings;
    private readonly IUserService _users;
    private readonly IAuditService _audit;
    private readonly IDialogService _dialogs;

    public SettingsViewModel(ISettingsService settings, IUserService users, IAuditService audit, IDialogService dialogs)
    {
        _settings = settings;
        _users = users;
        _audit = audit;
        _dialogs = dialogs;
    }

    public override string Title => "Settings";

    public ObservableCollection<TaxBracketRow> Brackets { get; } = new();

    public ObservableCollection<UserListItem> Users { get; } = new();

    public ObservableCollection<AuditLog> AuditEntries { get; } = new();

    [ObservableProperty]
    private TaxBracketRow? _selectedBracket;

    [ObservableProperty]
    private decimal _socialRate;

    [ObservableProperty]
    private decimal _pensionRate;

    [ObservableProperty]
    private decimal _overtimeMultiplier;

    [ObservableProperty]
    private decimal _overtimeThreshold;

    [ObservableProperty]
    private int _payDay;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ToggleUserCommand))]
    private UserListItem? _selectedUser;

    [ObservableProperty]
    private string? _auditText;

    [ObservableProperty]
    private DateTime? _auditFrom;

    [ObservableProperty]
    private DateTime? _auditTo;

    public override async Task OnNavigatedToAsync(object? parameter)
    {
        await LoadRulesAsync();
        await LoadUsersAsync();
        await SearchAuditAsync();
    }

    private Task LoadRulesAsync() => RunAsync(async () =>
    {
        Brackets.Clear();
        foreach (var b in await _settings.GetTaxBracketsAsync())
        {
            Brackets.Add(new TaxBracketRow { LowerBound = b.LowerBound, UpperBound = b.UpperBound, Rate = b.Rate });
        }

        var s = await _settings.GetSettingAsync();
        SocialRate = s.SocialContributionRate;
        PensionRate = s.PensionRate;
        OvertimeMultiplier = s.OvertimeMultiplier;
        OvertimeThreshold = s.WeeklyOvertimeThreshold;
        PayDay = s.PayDay;
    });

    private Task LoadUsersAsync() => RunAsync(async () =>
    {
        Users.Clear();
        foreach (var u in await _users.GetAllAsync())
        {
            Users.Add(u);
        }
    });

    [RelayCommand]
    private void AddBracket()
    {
        var last = Brackets.LastOrDefault();
        Brackets.Add(new TaxBracketRow { LowerBound = last?.UpperBound ?? last?.LowerBound ?? 0m, Rate = last?.Rate ?? 0m });
    }

    [RelayCommand]
    private void RemoveBracket()
    {
        if (SelectedBracket is not null)
        {
            Brackets.Remove(SelectedBracket);
        }
    }

    [RelayCommand]
    private async Task SaveRulesAsync()
    {
        var brackets = Brackets
            .Select(b => new TaxBracket { LowerBound = b.LowerBound, UpperBound = b.UpperBound, Rate = b.Rate })
            .ToList();

        var setting = new PayrollSetting
        {
            SocialContributionRate = SocialRate,
            PensionRate = PensionRate,
            OvertimeMultiplier = OvertimeMultiplier,
            WeeklyOvertimeThreshold = OvertimeThreshold,
            PayDay = PayDay
        };

        if (await RunAsync(() => _settings.SaveAsync(brackets, setting)))
        {
            _dialogs.ShowInfo("Payroll settings saved. They apply to the next calculation.");
            await LoadRulesAsync();
            await SearchAuditAsync();
        }
    }

    [RelayCommand]
    private Task ResetRulesAsync() => LoadRulesAsync();

    [RelayCommand(CanExecute = nameof(HasUser))]
    private async Task ToggleUserAsync()
    {
        var user = SelectedUser!;
        var action = user.IsActive ? "Disable" : "Enable";
        if (!_dialogs.Confirm($"{action} the account {user.Email}?", $"{action} user"))
        {
            return;
        }

        if (await RunAsync(() => _users.SetActiveAsync(user.Id, !user.IsActive), m => _dialogs.ShowError(m)))
        {
            await LoadUsersAsync();
        }
    }

    private bool HasUser() => SelectedUser is not null;

    [RelayCommand]
    private Task SearchAuditAsync() => RunAsync(async () =>
    {
        var entries = await _audit.QueryAsync(new AuditQuery { Text = AuditText, From = AuditFrom, To = AuditTo });
        AuditEntries.Clear();
        foreach (var e in entries)
        {
            AuditEntries.Add(e);
        }
    });
}
