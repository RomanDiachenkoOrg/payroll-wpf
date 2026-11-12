using Payroll.Core.Common;
using Payroll.Core.Domain;
using Payroll.Core.Security;
using Payroll.Data.Services;
using Payroll.Tests.Infrastructure;

namespace Payroll.Tests.Data;

public class AuthServiceTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private AuthService _sut = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _sut = new AuthService(_db, new PasswordHasher(1000), _db.Clock);
    }

    public Task DisposeAsync()
    {
        _db.Dispose();
        return Task.CompletedTask;
    }

    [Theory]
    [InlineData("admin@acme.test", UserRole.Admin)]
    [InlineData("MANAGER@acme.test", UserRole.Manager)]
    [InlineData(" employee@acme.test ", UserRole.Employee)]
    public async Task Demo_users_can_sign_in(string email, UserRole role)
    {
        var result = await _sut.SignInAsync(email, "Passw0rd!");

        Assert.True(result.Succeeded);
        Assert.Equal(role, result.User!.Role);
    }

    [Fact]
    public async Task Wrong_password_fails_with_generic_message()
    {
        var result = await _sut.SignInAsync("admin@acme.test", "wrong");

        Assert.False(result.Succeeded);
        Assert.Equal(AuthService.InvalidCredentialsMessage, result.Error);
    }

    [Fact]
    public async Task Disabled_account_cannot_sign_in()
    {
        var result = await _sut.SignInAsync("finance.lead@acme.test", "anything");

        Assert.False(result.Succeeded);
    }
}

public class ReportAndSettingsTests : IAsyncLifetime
{
    private TestDatabase _db = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _db.SignInAs(UserRole.Admin);
    }

    public Task DisposeAsync()
    {
        _db.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Cost_by_department_covers_paid_runs()
    {
        var sut = new ReportService(_db);
        var from = new DateTime(TestDatabase.Today.Year, TestDatabase.Today.Month, 1).AddMonths(-2);

        var rows = await sut.GetCostByDepartmentAsync(from, TestDatabase.Today);

        Assert.Equal(5, rows.Count);
        Assert.All(rows, r => Assert.Equal(r.Gross - r.IncomeTax - r.SocialContribution - r.Pension - r.OtherDeductions, r.Net));
    }

    [Fact]
    public async Task Default_rules_match_company_policy()
    {
        var sut = new SettingsService(_db, _db.User, _db.Clock);

        var rules = await sut.GetRulesAsync();

        Assert.Equal(3, rules.Brackets.Count);
        Assert.Equal(0.05m, rules.SocialContributionRate);
        Assert.Equal(0.03m, rules.PensionRate);
        Assert.Equal(40m, rules.WeeklyOvertimeThreshold);
    }

    [Fact]
    public async Task Gaps_between_brackets_are_rejected()
    {
        var sut = new SettingsService(_db, _db.User, _db.Clock);
        var brackets = new[]
        {
            new TaxBracket { LowerBound = 0, UpperBound = 1000, Rate = 0 },
            new TaxBracket { LowerBound = 1500, UpperBound = null, Rate = 0.2m }
        };

        await Assert.ThrowsAsync<DomainException>(() => sut.SaveAsync(brackets, new PayrollSetting()));
    }

    [Fact]
    public async Task Dashboard_reports_headcount_and_pending_timesheets()
    {
        var sut = new DashboardService(_db, _db.User, _db.Clock);

        var summary = await sut.GetSummaryAsync();

        Assert.Equal(22, summary.Headcount);
        Assert.True(summary.PendingTimesheets > 0);
        Assert.True(summary.LastPayrollGross > 0);
        Assert.Equal(new DateTime(2026, 11, 28), summary.NextPayDate);
    }
}
