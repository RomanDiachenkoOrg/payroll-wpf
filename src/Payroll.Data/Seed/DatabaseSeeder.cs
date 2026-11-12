using Microsoft.EntityFrameworkCore;
using Payroll.Core.Calculation;
using Payroll.Core.Common;
using Payroll.Core.Domain;
using Payroll.Core.Security;
using Payroll.Data.Services;

namespace Payroll.Data.Seed;

/// <summary>
/// Populates an empty database with demo data. Dates are relative to "today" so the
/// dashboard and pay runs always look current.
/// </summary>
public sealed class DatabaseSeeder
{
    private const string SeedUser = "system";

    private readonly IPasswordHasher _hasher;
    private readonly IClock _clock;
    private readonly PayslipGenerator _generator;

    public DatabaseSeeder(IPasswordHasher hasher, IClock clock, PayslipGenerator generator)
    {
        _hasher = hasher;
        _clock = clock;
        _generator = generator;
    }

    public async Task<bool> SeedAsync(PayrollDbContext db, CancellationToken ct = default)
    {
        if (await db.Departments.AnyAsync(ct))
        {
            return false;
        }

        var today = _clock.Today;

        SeedSettings(db);
        var departments = SeedDepartments(db);
        var deductionTypes = SeedDeductionTypes(db);
        await db.SaveChangesAsync(ct);

        var employees = SeedEmployees(db, departments, deductionTypes);
        await db.SaveChangesAsync(ct);

        SeedUsers(db, employees, departments);
        await db.SaveChangesAsync(ct);

        SeedTimesheets(db, employees, today);
        await db.SaveChangesAsync(ct);

        await SeedPayRunsAsync(db, today, ct);

        SeedAudit(db, today);
        await db.SaveChangesAsync(ct);

        return true;
    }

    private static void SeedSettings(PayrollDbContext db)
    {
        var order = 1;
        foreach (var rule in PayrollRules.Default.Brackets)
        {
            db.TaxBrackets.Add(new TaxBracket
            {
                SortOrder = order++,
                LowerBound = rule.LowerBound,
                UpperBound = rule.UpperBound,
                Rate = rule.Rate
            });
        }

        db.PayrollSettings.Add(new PayrollSetting());
    }

    private static Dictionary<string, Department> SeedDepartments(PayrollDbContext db)
    {
        var map = new Dictionary<string, Department>();
        foreach (var (name, code, costCenter) in SeedData.Departments)
        {
            var department = new Department { Name = name, Code = code, CostCenter = costCenter };
            db.Departments.Add(department);
            map[code] = department;
        }

        return map;
    }

    private static Dictionary<string, DeductionType> SeedDeductionTypes(PayrollDbContext db)
    {
        var map = new Dictionary<string, DeductionType>();
        foreach (var (code, name, amount) in SeedData.DeductionTypes)
        {
            var type = new DeductionType { Code = code, Name = name, DefaultAmount = amount };
            db.DeductionTypes.Add(type);
            map[code] = type;
        }

        return map;
    }

    private List<Employee> SeedEmployees(
        PayrollDbContext db,
        IReadOnlyDictionary<string, Department> departments,
        IReadOnlyDictionary<string, DeductionType> deductionTypes)
    {
        var list = new List<Employee>();
        var number = 1001;

        foreach (var seed in SeedData.Employees)
        {
            var employee = new Employee
            {
                EmployeeNumber = $"E{number++:D4}",
                FirstName = seed.FirstName,
                LastName = seed.LastName,
                Email = $"{seed.FirstName}.{seed.LastName}@acme.test".Replace("'", string.Empty).ToLowerInvariant(),
                Phone = seed.Phone,
                JobTitle = seed.JobTitle,
                Department = departments[seed.Department],
                HireDate = seed.HireDate,
                PayType = seed.PayType,
                AnnualSalary = seed.PayType == PayType.Salaried ? seed.Amount : null,
                HourlyRate = seed.PayType == PayType.Hourly ? seed.Amount : null,
                PensionOptIn = seed.Pension,
                Status = seed.Active ? EmployeeStatus.Active : EmployeeStatus.Inactive,
                TerminationDate = seed.Active ? null : _clock.Today.AddMonths(-3).Date
            };

            foreach (var code in seed.Deductions)
            {
                var type = deductionTypes[code];
                employee.Deductions.Add(new EmployeeDeduction { DeductionType = type, Amount = type.DefaultAmount });
            }

            foreach (var history in BuildSalaryHistory(seed))
            {
                employee.SalaryHistory.Add(history);
            }

            db.Employees.Add(employee);
            list.Add(employee);
        }

        return list;
    }

    private static IEnumerable<SalaryHistory> BuildSalaryHistory(SeedData.EmployeeSeed seed)
    {
        decimal Scale(decimal factor) => seed.PayType == PayType.Salaried
            ? Math.Round(seed.Amount * factor / 100m, MidpointRounding.AwayFromZero) * 100m
            : Math.Round(seed.Amount * factor * 4m, MidpointRounding.AwayFromZero) / 4m;

        SalaryHistory Entry(DateTime date, decimal amount, string reason) => new()
        {
            EffectiveDate = date,
            AnnualSalary = seed.PayType == PayType.Salaried ? amount : null,
            HourlyRate = seed.PayType == PayType.Hourly ? amount : null,
            Reason = reason,
            ChangedBy = SeedUser
        };

        if (seed.HireDate.Year <= 2023)
        {
            yield return Entry(seed.HireDate, Scale(0.88m), "Hire");
            yield return Entry(new DateTime(2025, 1, 1), Scale(0.95m), "Annual review");
            yield return Entry(new DateTime(2026, 1, 1), seed.Amount, "Annual review");
        }
        else if (seed.HireDate.Year == 2024)
        {
            yield return Entry(seed.HireDate, Scale(0.95m), "Hire");
            yield return Entry(new DateTime(2026, 1, 1), seed.Amount, "Annual review");
        }
        else
        {
            yield return Entry(seed.HireDate, seed.Amount, "Hire");
        }
    }

    private void SeedUsers(PayrollDbContext db, IReadOnlyList<Employee> employees, IReadOnlyDictionary<string, Department> departments)
    {
        var manager = employees.Single(e => e.LastName == "Johnson");
        var employee = employees.Single(e => e.LastName == "Kim");

        db.Users.AddRange(
            new User
            {
                Email = "admin@acme.test",
                DisplayName = "System Administrator",
                Role = UserRole.Admin,
                PasswordHash = _hasher.Hash(SeedData.DemoPassword)
            },
            new User
            {
                Email = "manager@acme.test",
                DisplayName = manager.FullName,
                Role = UserRole.Manager,
                EmployeeId = manager.Id,
                DepartmentId = departments["ENG"].Id,
                PasswordHash = _hasher.Hash(SeedData.DemoPassword)
            },
            new User
            {
                Email = "employee@acme.test",
                DisplayName = employee.FullName,
                Role = UserRole.Employee,
                EmployeeId = employee.Id,
                PasswordHash = _hasher.Hash(SeedData.DemoPassword)
            },
            new User
            {
                Email = "finance.lead@acme.test",
                DisplayName = "Henry Walker",
                Role = UserRole.Admin,
                EmployeeId = employees.Single(e => e.LastName == "Walker").Id,
                IsActive = false,
                PasswordHash = _hasher.Hash(Guid.NewGuid().ToString("N"))
            });
    }

    private static void SeedTimesheets(PayrollDbContext db, IReadOnlyList<Employee> employees, DateTime today)
    {
        var hourly = employees.Where(e => e.PayType == PayType.Hourly && e.IsActive).ToList();

        var currentWeek = Timesheet.StartOfWeek(today);
        var recentWeeks = new[] { currentWeek.AddDays(-7), currentWeek };
        var historyStart = new DateTime(today.Year, today.Month, 1).AddMonths(-2);

        // Fully approved history for the last two months.
        var week = Timesheet.StartOfWeek(historyStart);
        if (week < historyStart)
        {
            week = week.AddDays(7);
        }

        var weekIndex = 0;
        for (; week < recentWeeks[0]; week = week.AddDays(7), weekIndex++)
        {
            for (var i = 0; i < hourly.Count; i++)
            {
                var pattern = SeedData.WeekPatterns[(i + weekIndex) % SeedData.WeekPatterns.Length];
                db.Timesheets.Add(BuildSheet(hourly[i], week, pattern, TimesheetStatus.Approved, null));
            }
        }

        // Recent weeks have a mix of statuses so every screen has something to work with.
        var lastWeekStatus = new Dictionary<string, TimesheetStatus>
        {
            ["Kim"] = TimesheetStatus.Submitted,
            ["Haddad"] = TimesheetStatus.Approved,
            ["Thompson"] = TimesheetStatus.Approved,
            ["Fischer"] = TimesheetStatus.Approved,
            ["Martinez"] = TimesheetStatus.Approved,
            ["Green"] = TimesheetStatus.Rejected,
            ["Alvarez"] = TimesheetStatus.Approved,
            ["Tanaka"] = TimesheetStatus.Approved
        };

        var thisWeekStatus = new Dictionary<string, TimesheetStatus>
        {
            ["Kim"] = TimesheetStatus.Draft,
            ["Haddad"] = TimesheetStatus.Submitted,
            ["Thompson"] = TimesheetStatus.Submitted,
            ["Fischer"] = TimesheetStatus.Rejected,
            ["Martinez"] = TimesheetStatus.Submitted,
            ["Green"] = TimesheetStatus.Draft,
            ["Alvarez"] = TimesheetStatus.Draft,
            ["Tanaka"] = TimesheetStatus.Submitted
        };

        for (var i = 0; i < hourly.Count; i++)
        {
            var e = hourly[i];
            var p1 = SeedData.WeekPatterns[(i + 1) % SeedData.WeekPatterns.Length];
            var p2 = SeedData.WeekPatterns[(i + 2) % SeedData.WeekPatterns.Length];

            var s1 = lastWeekStatus.GetValueOrDefault(e.LastName, TimesheetStatus.Approved);
            var s2 = thisWeekStatus.GetValueOrDefault(e.LastName, TimesheetStatus.Draft);

            db.Timesheets.Add(BuildSheet(e, recentWeeks[0], p1, s1, "Saturday hours were not pre-approved."));
            db.Timesheets.Add(BuildSheet(e, recentWeeks[1], TrimFuture(p2, recentWeeks[1], today), s2,
                "Please split the hours for the on-call shift."));
        }
    }

    private static decimal[] TrimFuture(decimal[] pattern, DateTime weekStart, DateTime today)
    {
        var copy = (decimal[])pattern.Clone();
        for (var d = 0; d < copy.Length; d++)
        {
            if (weekStart.AddDays(d) > today)
            {
                copy[d] = 0m;
            }
        }

        return copy;
    }

    private static Timesheet BuildSheet(Employee employee, DateTime weekStart, decimal[] pattern, TimesheetStatus status, string? rejection)
    {
        var sheet = new Timesheet
        {
            Employee = employee,
            WeekStart = weekStart,
            Status = status
        };

        for (var d = 0; d < Timesheet.DaysPerWeek; d++)
        {
            sheet.Entries.Add(new TimesheetEntry { WorkDate = weekStart.AddDays(d), Hours = pattern[d] });
        }

        if (status != TimesheetStatus.Draft)
        {
            sheet.SubmittedAt = weekStart.AddDays(4).AddHours(17);
        }

        if (status is TimesheetStatus.Approved or TimesheetStatus.Rejected)
        {
            sheet.ReviewedAt = weekStart.AddDays(7).AddHours(10);
            sheet.ReviewedBy = employee.Department?.Code == "ENG" ? "manager@acme.test" : "admin@acme.test";
        }

        if (status == TimesheetStatus.Rejected)
        {
            sheet.RejectionReason = rejection;
        }

        return sheet;
    }

    private async Task SeedPayRunsAsync(PayrollDbContext db, DateTime today, CancellationToken ct)
    {
        var currentMonth = new DateTime(today.Year, today.Month, 1);

        foreach (var monthsAgo in new[] { 2, 1 })
        {
            var start = currentMonth.AddMonths(-monthsAgo);
            var end = start.AddMonths(1).AddDays(-1);
            var payDate = new DateTime(start.Year, start.Month, Math.Min(28, DateTime.DaysInMonth(start.Year, start.Month)));

            var run = new PayRun
            {
                PeriodStart = start,
                PeriodEnd = end,
                PayDate = payDate,
                Status = PayRunStatus.Draft,
                CreatedAt = start.AddDays(20).AddHours(9),
                CreatedBy = "admin@acme.test"
            };

            db.PayRuns.Add(run);
            await db.SaveChangesAsync(ct);

            var payslips = await _generator.GenerateAsync(db, run, ct);
            db.Payslips.AddRange(payslips);

            run.Status = PayRunStatus.Paid;
            run.CalculatedAt = start.AddDays(22).AddHours(14);
            run.ApprovedAt = start.AddDays(23).AddHours(11);
            run.ApprovedBy = "admin@acme.test";
            run.PaidAt = payDate.AddHours(9);
            await db.SaveChangesAsync(ct);
        }

        db.PayRuns.Add(new PayRun
        {
            PeriodStart = currentMonth,
            PeriodEnd = currentMonth.AddMonths(1).AddDays(-1),
            PayDate = new DateTime(currentMonth.Year, currentMonth.Month, Math.Min(28, DateTime.DaysInMonth(currentMonth.Year, currentMonth.Month))),
            Status = PayRunStatus.Draft,
            CreatedAt = today.AddHours(8),
            CreatedBy = "admin@acme.test"
        });
        await db.SaveChangesAsync(ct);
    }

    private static void SeedAudit(PayrollDbContext db, DateTime today)
    {
        var currentMonth = new DateTime(today.Year, today.Month, 1);
        var twoAgo = currentMonth.AddMonths(-2);
        var oneAgo = currentMonth.AddMonths(-1);

        (DateTime When, string User, string Action, string Entity, string Details)[] entries =
        {
            (twoAgo.AddDays(20).AddHours(9), "admin@acme.test", "Create", nameof(PayRun), twoAgo.ToString("MMMM yyyy")),
            (twoAgo.AddDays(22).AddHours(14), "admin@acme.test", "Calculate", nameof(PayRun), twoAgo.ToString("MMMM yyyy")),
            (twoAgo.AddDays(23).AddHours(11), "admin@acme.test", "Approve", nameof(PayRun), twoAgo.ToString("MMMM yyyy")),
            (twoAgo.AddDays(27).AddHours(9), "admin@acme.test", "MarkPaid", nameof(PayRun), twoAgo.ToString("MMMM yyyy")),
            (oneAgo.AddDays(3).AddHours(10), "admin@acme.test", "Raise", nameof(Employee), "Annual salary 92,000.00 -> 98,000.00"),
            (oneAgo.AddDays(20).AddHours(9), "admin@acme.test", "Create", nameof(PayRun), oneAgo.ToString("MMMM yyyy")),
            (oneAgo.AddDays(22).AddHours(14), "admin@acme.test", "Calculate", nameof(PayRun), oneAgo.ToString("MMMM yyyy")),
            (oneAgo.AddDays(23).AddHours(11), "admin@acme.test", "Approve", nameof(PayRun), oneAgo.ToString("MMMM yyyy")),
            (oneAgo.AddDays(27).AddHours(9), "admin@acme.test", "MarkPaid", nameof(PayRun), oneAgo.ToString("MMMM yyyy")),
            (today.AddDays(-6).AddHours(16), "manager@acme.test", "Approve", nameof(Timesheet), "Farid Haddad"),
            (today.AddDays(-3).AddHours(11), "admin@acme.test", "Deactivate", nameof(Employee), "Umar Siddiqui"),
            (today.AddHours(8), "admin@acme.test", "Create", nameof(PayRun), currentMonth.ToString("MMMM yyyy"))
        };

        foreach (var e in entries)
        {
            db.AuditLogs.Add(new AuditLog
            {
                Timestamp = e.When,
                UserEmail = e.User,
                Action = e.Action,
                EntityType = e.Entity,
                Details = e.Details
            });
        }
    }
}
