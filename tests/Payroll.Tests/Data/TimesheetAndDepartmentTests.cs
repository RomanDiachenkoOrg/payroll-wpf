using Microsoft.EntityFrameworkCore;
using Payroll.Core.Common;
using Payroll.Core.Domain;
using Payroll.Data.Services;
using Payroll.Tests.Infrastructure;

namespace Payroll.Tests.Data;

public class TimesheetServiceTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private TimesheetService _sut = null!;
    private Employee _david = null!;
    private Employee _rosa = null!;
    private int _engineeringId;

    public async Task InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _sut = new TimesheetService(_db, _db.User, _db.Clock);

        await using var ctx = _db.CreateDbContext();
        _david = await ctx.Employees.SingleAsync(e => e.LastName == "Kim");
        _rosa = await ctx.Employees.SingleAsync(e => e.LastName == "Martinez");
        _engineeringId = _david.DepartmentId;
    }

    public Task DisposeAsync()
    {
        _db.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Employee_can_fill_and_submit_own_draft()
    {
        _db.SignInAs(UserRole.Employee, employeeId: _david.Id);
        var draft = (await _sut.GetListAsync(new TimesheetFilter { EmployeeId = _david.Id, Status = TimesheetStatus.Draft })).Single();

        await _sut.SaveAsync(draft.Id, new[] { 8m, 8m, 8m, 0m, 0m, 0m, 0m }, "Short week");
        await _sut.SubmitAsync(draft.Id);

        var sheet = await _sut.GetAsync(draft.Id);
        Assert.Equal(TimesheetStatus.Submitted, sheet!.Status);
        Assert.Equal(24m, sheet.TotalHours);
    }

    [Fact]
    public async Task Hours_above_24_per_day_are_rejected()
    {
        _db.SignInAs(UserRole.Employee, employeeId: _david.Id);
        var draft = (await _sut.GetListAsync(new TimesheetFilter { EmployeeId = _david.Id, Status = TimesheetStatus.Draft })).Single();

        await Assert.ThrowsAsync<DomainException>(() =>
            _sut.SaveAsync(draft.Id, new[] { 25m, 0m, 0m, 0m, 0m, 0m, 0m }, null));
    }

    [Fact]
    public async Task Manager_approves_submitted_timesheet_in_own_department()
    {
        _db.SignInAs(UserRole.Manager, departmentId: _engineeringId);
        var submitted = (await _sut.GetListAsync(new TimesheetFilter { EmployeeId = _david.Id, Status = TimesheetStatus.Submitted })).Single();

        await _sut.ApproveAsync(submitted.Id);

        var sheet = await _sut.GetAsync(submitted.Id);
        Assert.Equal(TimesheetStatus.Approved, sheet!.Status);
        Assert.Equal("manager@acme.test", sheet.ReviewedBy);
    }

    [Fact]
    public async Task Manager_cannot_review_other_departments()
    {
        _db.SignInAs(UserRole.Manager, departmentId: _engineeringId);
        var submitted = (await _sut.GetListAsync(new TimesheetFilter { EmployeeId = _rosa.Id, Status = TimesheetStatus.Submitted })).Single();

        await Assert.ThrowsAsync<DomainException>(() => _sut.ApproveAsync(submitted.Id));
    }

    [Fact]
    public async Task Reject_requires_a_reason()
    {
        _db.SignInAs(UserRole.Admin);
        var submitted = (await _sut.GetListAsync(new TimesheetFilter { Status = TimesheetStatus.Submitted })).First();

        await Assert.ThrowsAsync<DomainException>(() => _sut.RejectAsync(submitted.Id, "  "));
    }

    [Fact]
    public async Task Cannot_create_duplicate_week()
    {
        _db.SignInAs(UserRole.Employee, employeeId: _david.Id);

        await Assert.ThrowsAsync<DomainException>(() => _sut.CreateAsync(_david.Id, TestDatabase.Today));
    }
}

public class DepartmentServiceTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private DepartmentService _sut = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _db.SignInAs(UserRole.Admin);
        _sut = new DepartmentService(_db, _db.User, _db.Clock);
    }

    public Task DisposeAsync()
    {
        _db.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Lists_five_seeded_departments_with_headcount()
    {
        var departments = await _sut.GetAllAsync();

        Assert.Equal(5, departments.Count);
        Assert.Equal(6, departments.Single(d => d.Code == "ENG").ActiveEmployees);
    }

    [Fact]
    public async Task Cannot_delete_department_with_active_employees()
    {
        var finance = (await _sut.GetAllAsync()).Single(d => d.Code == "FIN");

        var ex = await Assert.ThrowsAsync<DomainException>(() => _sut.DeleteAsync(finance.Id));
        Assert.Contains("active employee", ex.Message);
    }

    [Fact]
    public async Task Empty_department_can_be_created_and_deleted()
    {
        var created = await _sut.CreateAsync("Legal", "leg", null);
        Assert.Equal("LEG", created.Code);

        await _sut.DeleteAsync(created.Id);

        Assert.DoesNotContain(await _sut.GetAllAsync(), d => d.Id == created.Id);
    }

    [Fact]
    public async Task Duplicate_code_is_rejected()
    {
        await Assert.ThrowsAsync<DomainException>(() => _sut.CreateAsync("Engineering 2", "ENG", null));
    }
}
