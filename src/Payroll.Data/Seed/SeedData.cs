using Payroll.Core.Domain;

namespace Payroll.Data.Seed;

internal static class SeedData
{
    public const string DemoPassword = "Passw0rd!";

    public static readonly (string Name, string Code, string CostCenter)[] Departments =
    {
        ("Engineering", "ENG", "CC-100"),
        ("Finance", "FIN", "CC-200"),
        ("Sales", "SAL", "CC-300"),
        ("Operations", "OPS", "CC-400"),
        ("HR", "HR", "CC-500")
    };

    public static readonly (string Code, string Name, decimal Amount)[] DeductionTypes =
    {
        ("HEALTH", "Health insurance", 120m),
        ("DENTAL", "Dental plan", 25m),
        ("UNION", "Union dues", 15m),
        ("PARKING", "Parking permit", 40m)
    };

    public sealed record EmployeeSeed(
        string FirstName,
        string LastName,
        string JobTitle,
        string Department,
        PayType PayType,
        decimal Amount,
        DateTime HireDate,
        bool Pension,
        bool Active,
        string[] Deductions,
        string? Phone = null);

    public static readonly EmployeeSeed[] Employees =
    {
        new("Alice", "Johnson", "Engineering Manager", "ENG", PayType.Salaried, 120_000m, new(2017, 3, 6), true, true, new[] { "HEALTH", "DENTAL" }, "+1 555 0101"),
        new("Brian", "Lee", "Senior Software Engineer", "ENG", PayType.Salaried, 105_000m, new(2019, 8, 19), true, true, new[] { "HEALTH" }, "+1 555 0102"),
        new("Carla", "Mendes", "Software Engineer", "ENG", PayType.Salaried, 88_000m, new(2022, 1, 10), false, true, new[] { "HEALTH" }),
        new("David", "Kim", "QA Engineer", "ENG", PayType.Hourly, 42.50m, new(2021, 5, 3), true, true, new[] { "HEALTH", "PARKING" }, "+1 555 0104"),
        new("Emma", "Davis", "DevOps Engineer", "ENG", PayType.Salaried, 97_000m, new(2020, 11, 2), true, true, new[] { "HEALTH", "DENTAL" }),
        new("Farid", "Haddad", "Junior Developer", "ENG", PayType.Hourly, 28.00m, new(2024, 6, 17), false, true, Array.Empty<string>()),
        new("Grace", "Novak", "Software Engineer", "ENG", PayType.Salaried, 86_000m, new(2018, 4, 9), true, false, new[] { "HEALTH" }),
        new("Henry", "Walker", "Finance Director", "FIN", PayType.Salaried, 115_000m, new(2015, 2, 2), true, true, new[] { "HEALTH", "DENTAL", "PARKING" }, "+1 555 0108"),
        new("Isabel", "Cruz", "Accountant", "FIN", PayType.Salaried, 64_000m, new(2021, 9, 13), true, true, new[] { "HEALTH" }),
        new("Jack", "Thompson", "Payroll Specialist", "FIN", PayType.Hourly, 31.00m, new(2023, 2, 20), false, true, new[] { "UNION" }),
        new("Karen", "White", "Sales Manager", "SAL", PayType.Salaried, 98_000m, new(2016, 7, 11), true, true, new[] { "HEALTH", "PARKING" }, "+1 555 0111"),
        new("Liam", "O'Brien", "Account Executive", "SAL", PayType.Salaried, 72_000m, new(2020, 3, 2), false, true, new[] { "HEALTH" }),
        new("Mia", "Rossi", "Account Executive", "SAL", PayType.Salaried, 70_000m, new(2022, 10, 3), true, true, new[] { "DENTAL" }),
        new("Noah", "Fischer", "Sales Associate", "SAL", PayType.Hourly, 22.00m, new(2024, 1, 15), false, true, Array.Empty<string>()),
        new("Olivia", "Brown", "Sales Associate", "SAL", PayType.Hourly, 22.00m, new(2022, 4, 4), false, false, Array.Empty<string>()),
        new("Paul", "Schmidt", "Sales Development Rep", "SAL", PayType.Salaried, 52_000m, new(2025, 2, 3), false, true, new[] { "HEALTH" }),
        new("Quinn", "Taylor", "Operations Manager", "OPS", PayType.Salaried, 92_000m, new(2018, 9, 24), true, true, new[] { "HEALTH", "DENTAL" }, "+1 555 0117"),
        new("Rosa", "Martinez", "Warehouse Lead", "OPS", PayType.Hourly, 26.50m, new(2019, 1, 7), true, true, new[] { "HEALTH", "UNION" }),
        new("Samuel", "Green", "Warehouse Associate", "OPS", PayType.Hourly, 19.75m, new(2023, 6, 5), false, true, new[] { "UNION" }),
        new("Tara", "Patel", "Logistics Coordinator", "OPS", PayType.Salaried, 58_000m, new(2021, 3, 15), true, true, new[] { "HEALTH" }),
        new("Umar", "Siddiqui", "Warehouse Associate", "OPS", PayType.Hourly, 19.75m, new(2022, 8, 1), false, false, new[] { "UNION" }),
        new("Victor", "Alvarez", "Facilities Technician", "OPS", PayType.Hourly, 24.00m, new(2020, 5, 18), true, true, new[] { "HEALTH", "UNION" }),
        new("Wendy", "Clark", "HR Manager", "HR", PayType.Salaried, 90_000m, new(2017, 10, 2), true, true, new[] { "HEALTH", "DENTAL" }, "+1 555 0123"),
        new("Xavier", "Dubois", "Recruiter", "HR", PayType.Salaried, 61_000m, new(2023, 11, 6), false, true, new[] { "HEALTH" }),
        new("Yuki", "Tanaka", "HR Coordinator", "HR", PayType.Hourly, 25.00m, new(2024, 9, 9), true, true, new[] { "DENTAL" })
    };

    /// <summary>Daily hour patterns used to generate timesheets (Mon..Sun).</summary>
    public static readonly decimal[][] WeekPatterns =
    {
        new[] { 8m, 8m, 8m, 8m, 8m, 0m, 0m },
        new[] { 9m, 9m, 8m, 9m, 8m, 2m, 0m },
        new[] { 8m, 8m, 7.5m, 8m, 6m, 0m, 0m },
        new[] { 8m, 10m, 8m, 10m, 8m, 0m, 0m }
    };
}
