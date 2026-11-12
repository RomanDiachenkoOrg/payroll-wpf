# Acme Payroll (WPF)

A Windows desktop application for running a small company's payroll: employees and departments,
weekly timesheets with manager approval, monthly pay runs with tax and deduction calculation,
printable payslips and cost reports.

![CI](https://github.com/RomanDiachenkoOrg/payroll-wpf/actions/workflows/ci.yml/badge.svg)

## Tech stack

| Area | Technology |
| --- | --- |
| UI | .NET 8, WPF, MVVM with [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/) (source generators, `RelayCommand`, `ObservableValidator`) |
| Composition | `Microsoft.Extensions.Hosting` (dependency injection, logging, configuration) |
| Data | EF Core 8 + SQLite, code-first migrations |
| Domain | Plain C# class library (payroll calculation, tax brackets, overtime) |
| Tests | xUnit, SQLite in-memory |
| CI | GitHub Actions on `windows-latest` |

## Prerequisites

- Windows 10 (1809+) or Windows 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) 8.0.100 or newer (`dotnet --version`)
- Optional: Visual Studio 2022 17.8+ or JetBrains Rider 2023.3+

## How to run

```powershell
git clone https://github.com/RomanDiachenkoOrg/payroll-wpf.git
cd payroll-wpf
dotnet run --project src/Payroll.Wpf
```

On first start the app creates the database at `%LOCALAPPDATA%\AcmePayroll\payroll.db`, applies the
EF Core migrations and loads demo data. To start from scratch, close the app and delete that file.

A different database file can be used with `dotnet run --project src/Payroll.Wpf -- --Database:Path=C:\temp\payroll.db`.

Prebuilt binaries: every CI run uploads the `Payroll.Wpf-win-x64` artifact (framework-dependent;
needs the .NET 8 Desktop Runtime). Unzip it and start `Payroll.Wpf.exe`.

## Demo accounts

All demo accounts use the password `Passw0rd!`.

| Email | Role | Can do |
| --- | --- | --- |
| `admin@acme.test` | Admin | Everything: employees, departments, pay runs, settings, users, audit log |
| `manager@acme.test` | Manager (Engineering) | Dashboard, employee list, approve / reject Engineering timesheets, reports |
| `employee@acme.test` | Employee (David Kim) | Own profile and payslips, own timesheets (create, edit, submit) |

Seed data: 5 departments, 25 employees (salaried and hourly, 3 inactive), salary history, timesheets in
every status, two paid pay runs for the previous months and a draft pay run for the current month.

## Screens

| Screen | Roles | Highlights |
| --- | --- | --- |
| Sign in | all | Field validation, wrong-password message, sign out from the side menu |
| Dashboard | Admin, Manager | Headcount, last payroll totals, pending timesheets, next pay date, gross-by-department chart |
| Employees | Admin, Manager | Search, department / status filters, sortable columns, paging; create / edit dialog with validation; deactivate with confirmation |
| Employee detail / My profile | all | Profile, salary history with "Add raise", deductions, payslips |
| Timesheets / My timesheets | all | Status filter, create weekly timesheet, 7-day editor (0-24 h per day), submit, approve / reject with reason |
| Pay runs | Admin | Create for a month, calculate, review payslip lines, approve, mark paid (locked), CSV export |
| Payslip | all (own only for employees) | Breakdown, print preview (FlowDocument), print, CSV export |
| Departments | Admin | Create / edit / delete (blocked while the department has employees) |
| Reports | Admin, Manager | Payroll cost by department for a date range, CSV export |
| Settings | Admin | Tax brackets and rates, users (enable / disable), audit log with filters |

### Payroll rules

- Salaried: gross = annual salary / 12
- Hourly: gross = rate x regular hours + rate x 1.5 x overtime hours (overtime = hours above 40 in a week; approved timesheets only)
- Income tax on monthly gross, progressive: 0-1,000 at 0%, 1,000-4,000 at 15%, above 4,000 at 25%
- Social contribution 5% of gross; pension 3% of gross when the employee opted in
- Fixed monthly deductions per employee (health insurance, dental, union dues, parking)
- Net = gross - tax - social - pension - other; amounts in USD rounded to cents

Rates and brackets can be changed under **Settings**.

## Project structure

```
Payroll.sln
├─ src/
│  ├─ Payroll.Core/          Domain entities, payroll/tax/overtime calculation, CSV builder, password hashing
│  ├─ Payroll.Data/          EF Core DbContext, configurations, migrations, seed data, application services
│  │  ├─ Migrations/
│  │  ├─ Seed/
│  │  └─ Services/
│  └─ Payroll.Wpf/           WPF app (net8.0-windows)
│     ├─ Themes/             Colors, control styles, DataGrid styles
│     ├─ Views/              Windows and page views (+ ViewTemplates.xaml mapping view models to views)
│     ├─ ViewModels/         One view model per screen
│     ├─ Services/           Navigation, dialogs, session, printing
│     └─ Converters/
└─ tests/
   └─ Payroll.Tests/         xUnit tests for calculation and services (SQLite in-memory)
```

UI automation: the main controls carry `AutomationProperties.AutomationId` values
(e.g. `LoginEmail`, `LoginPassword`, `LoginButton`, `NavigationMenu`, `EmployeesGrid`, `EmployeeSearch`,
`TimesheetsGrid`, `PayRunsGrid`, `MarkPaidButton`).

## Running the tests

```powershell
dotnet test
```

The test project only references `Payroll.Core` and `Payroll.Data` (both `net8.0`), so it also runs on
Linux/macOS: `dotnet test tests/Payroll.Tests`.

## Database migrations

```powershell
dotnet tool install --global dotnet-ef --version 8.0.11
dotnet ef migrations add <Name> --project src/Payroll.Data --startup-project src/Payroll.Data --output-dir Migrations
```

Migrations are applied automatically when the app starts.
