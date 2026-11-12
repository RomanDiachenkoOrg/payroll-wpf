using Microsoft.EntityFrameworkCore;
using Payroll.Core.Common;
using Payroll.Core.Domain;
using Payroll.Data.Services;
using Payroll.Tests.Infrastructure;

namespace Payroll.Tests.Data;

public class EmployeeServiceTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private EmployeeService _sut = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _db.SignInAs(UserRole.Admin);
        _sut = new EmployeeService(_db, _db.User, _db.Clock);
    }

    public Task DisposeAsync()
    {
        _db.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Seed_contains_25_employees_with_some_inactive()
    {
        var all = await _sut.SearchAsync(new EmployeeQuery { PageSize = 100 });
        var inactive = await _sut.SearchAsync(new EmployeeQuery { Status = EmployeeStatus.Inactive, PageSize = 100 });

        Assert.Equal(25, all.TotalCount);
        Assert.Equal(3, inactive.TotalCount);
    }

    [Fact]
    public async Task Search_filters_by_department_and_text()
    {
        await using var ctx = _db.CreateDbContext();
        var engineering = await ctx.Departments.SingleAsync(d => d.Code == "ENG");

        var result = await _sut.SearchAsync(new EmployeeQuery { DepartmentId = engineering.Id, Search = "kim" });

        var item = Assert.Single(result.Items);
        Assert.Equal("David Kim", item.FullName);
    }

    [Fact]
    public async Task First_page_is_limited_to_page_size()
    {
        var result = await _sut.SearchAsync(new EmployeeQuery { Page = 1, PageSize = 10 });

        Assert.Equal(10, result.Items.Count);
        Assert.Equal(25, result.TotalCount);
    }

    [Fact]
    public async Task Sorts_by_hire_date_descending()
    {
        var result = await _sut.SearchAsync(new EmployeeQuery
        {
            SortBy = EmployeeSortFields.HireDate,
            Descending = true,
            PageSize = 3
        });

        Assert.Equal("Paul Schmidt", result.Items[0].FullName);
    }

    [Fact]
    public async Task Create_rejects_duplicate_email()
    {
        var model = NewEmployee();
        model.Email = "Alice.Johnson@acme.test";

        var ex = await Assert.ThrowsAsync<DomainException>(() => _sut.CreateAsync(model));
        Assert.Contains("already uses", ex.Message);
    }

    [Fact]
    public async Task Create_rejects_hire_date_in_the_future()
    {
        var model = NewEmployee();
        model.HireDate = TestDatabase.Today.AddDays(30);

        await Assert.ThrowsAsync<DomainException>(() => _sut.CreateAsync(model));
    }

    [Fact]
    public async Task Create_assigns_number_and_records_salary_history()
    {
        var created = await _sut.CreateAsync(NewEmployee());

        var loaded = await _sut.GetAsync(created.Id);
        Assert.NotNull(loaded);
        Assert.Equal("E1026", loaded!.EmployeeNumber);
        Assert.Single(loaded.SalaryHistory);
    }

    [Fact]
    public async Task Non_admin_cannot_create_employees()
    {
        _db.SignInAs(UserRole.Manager);

        await Assert.ThrowsAsync<DomainException>(() => _sut.CreateAsync(NewEmployee()));
    }

    [Fact]
    public async Task Raise_updates_salary_and_adds_history()
    {
        var created = await _sut.CreateAsync(NewEmployee());

        await _sut.AddRaiseAsync(created.Id, TestDatabase.Today, 66_000m, "Promotion");

        var loaded = await _sut.GetAsync(created.Id);
        Assert.Equal(66_000m, loaded!.AnnualSalary);
        Assert.Equal(2, loaded.SalaryHistory.Count);
    }

    [Fact]
    public async Task Deactivate_sets_status_and_termination_date()
    {
        var created = await _sut.CreateAsync(NewEmployee());

        await _sut.DeactivateAsync(created.Id);

        var loaded = await _sut.GetAsync(created.Id);
        Assert.Equal(EmployeeStatus.Inactive, loaded!.Status);
        Assert.Equal(TestDatabase.Today, loaded.TerminationDate);
    }

    private static EmployeeEditModel NewEmployee() => new()
    {
        FirstName = "Zoe",
        LastName = "Young",
        Email = "zoe.young@acme.test",
        JobTitle = "Analyst",
        DepartmentId = 2,
        HireDate = new DateTime(2026, 10, 1),
        PayType = PayType.Salaried,
        AnnualSalary = 60_000m
    };
}
