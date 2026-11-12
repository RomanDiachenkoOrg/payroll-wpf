using Payroll.Core.Calculation;
using Payroll.Core.Common;
using Payroll.Core.Domain;
using Payroll.Data.Services;
using Payroll.Tests.Infrastructure;

namespace Payroll.Tests.Data;

public class PayRunServiceTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private PayRunService _sut = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _db.SignInAs(UserRole.Admin);
        _sut = new PayRunService(_db, new PayslipGenerator(new PayrollCalculator()), _db.User, _db.Clock);
    }

    public Task DisposeAsync()
    {
        _db.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Seed_has_two_paid_runs_and_one_draft()
    {
        var runs = await _sut.GetAllAsync();

        Assert.Equal(2, runs.Count(r => r.Status == PayRunStatus.Paid));
        Assert.Single(runs, r => r.Status == PayRunStatus.Draft);
        Assert.All(runs.Where(r => r.IsLocked), r => Assert.True(r.PayslipCount > 0));
    }

    [Fact]
    public async Task Full_workflow_draft_to_paid()
    {
        var draft = (await _sut.GetAllAsync()).Single(r => r.Status == PayRunStatus.Draft);

        await _sut.CalculateAsync(draft.Id);
        var calculated = await _sut.GetAsync(draft.Id);
        Assert.Equal(PayRunStatus.Calculated, calculated!.Status);
        Assert.NotEmpty(calculated.Payslips);
        Assert.All(calculated.Payslips, p => Assert.Equal(p.Gross - p.TotalDeductions, p.Net));

        await _sut.ApproveAsync(draft.Id);
        await _sut.MarkPaidAsync(draft.Id);

        var paid = await _sut.GetAsync(draft.Id);
        Assert.Equal(PayRunStatus.Paid, paid!.Status);
        Assert.True(paid.IsLocked);
    }

    [Fact]
    public async Task Paid_run_cannot_be_recalculated_or_deleted()
    {
        var paid = (await _sut.GetAllAsync()).First(r => r.Status == PayRunStatus.Paid);

        await Assert.ThrowsAsync<DomainException>(() => _sut.CalculateAsync(paid.Id));
        await Assert.ThrowsAsync<DomainException>(() => _sut.DeleteAsync(paid.Id));
    }

    [Fact]
    public async Task Draft_run_cannot_be_approved()
    {
        var draft = (await _sut.GetAllAsync()).Single(r => r.Status == PayRunStatus.Draft);

        await Assert.ThrowsAsync<DomainException>(() => _sut.ApproveAsync(draft.Id));
    }

    [Fact]
    public async Task Only_one_run_per_period()
    {
        await Assert.ThrowsAsync<DomainException>(() => _sut.CreateAsync(TestDatabase.Today.Year, TestDatabase.Today.Month));
    }

    [Fact]
    public async Task Calculation_only_uses_approved_timesheets()
    {
        var draft = (await _sut.GetAllAsync()).Single(r => r.Status == PayRunStatus.Draft);
        await _sut.CalculateAsync(draft.Id);

        var run = await _sut.GetAsync(draft.Id);

        // David Kim has no approved timesheet in the current month yet.
        Assert.DoesNotContain(run!.Payslips, p => p.Employee!.LastName == "Kim");
        Assert.Contains(run.Payslips, p => p.Employee!.LastName == "Johnson");
    }
}
