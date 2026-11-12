using Microsoft.EntityFrameworkCore;
using Payroll.Core.Calculation;
using Payroll.Core.Common;
using Payroll.Core.Domain;

namespace Payroll.Data.Services;

public interface ISettingsService
{
    Task<PayrollRules> GetRulesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<TaxBracket>> GetTaxBracketsAsync(CancellationToken ct = default);

    Task<PayrollSetting> GetSettingAsync(CancellationToken ct = default);

    Task SaveAsync(IReadOnlyList<TaxBracket> brackets, PayrollSetting setting, CancellationToken ct = default);
}

public sealed class SettingsService : ISettingsService
{
    private readonly IDbContextFactory<PayrollDbContext> _factory;
    private readonly IUserContext _user;
    private readonly IClock _clock;

    public SettingsService(IDbContextFactory<PayrollDbContext> factory, IUserContext user, IClock clock)
    {
        _factory = factory;
        _user = user;
        _clock = clock;
    }

    public async Task<PayrollRules> GetRulesAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await PayrollRulesLoader.LoadAsync(db, ct);
    }

    public async Task<IReadOnlyList<TaxBracket>> GetTaxBracketsAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.TaxBrackets.AsNoTracking().OrderBy(b => b.SortOrder).ToListAsync(ct);
    }

    public async Task<PayrollSetting> GetSettingAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.PayrollSettings.AsNoTracking().FirstOrDefaultAsync(ct) ?? new PayrollSetting();
    }

    public async Task SaveAsync(IReadOnlyList<TaxBracket> brackets, PayrollSetting setting, CancellationToken ct = default)
    {
        if (!_user.IsAdmin())
        {
            throw new DomainException("Only administrators can change payroll settings.");
        }

        ValidateBrackets(brackets);
        ValidateSetting(setting);

        await using var db = await _factory.CreateDbContextAsync(ct);

        db.TaxBrackets.RemoveRange(await db.TaxBrackets.ToListAsync(ct));
        var order = 1;
        foreach (var b in brackets.OrderBy(b => b.LowerBound))
        {
            db.TaxBrackets.Add(new TaxBracket
            {
                SortOrder = order++,
                LowerBound = b.LowerBound,
                UpperBound = b.UpperBound,
                Rate = b.Rate
            });
        }

        var existing = await db.PayrollSettings.FirstOrDefaultAsync(ct);
        if (existing is null)
        {
            existing = new PayrollSetting();
            db.PayrollSettings.Add(existing);
        }

        existing.SocialContributionRate = setting.SocialContributionRate;
        existing.PensionRate = setting.PensionRate;
        existing.OvertimeMultiplier = setting.OvertimeMultiplier;
        existing.WeeklyOvertimeThreshold = setting.WeeklyOvertimeThreshold;
        existing.PayDay = setting.PayDay;

        db.Audit(_user, _clock, "Update", "Settings", null,
            $"{brackets.Count} tax brackets; social {setting.SocialContributionRate:P1}, pension {setting.PensionRate:P1}");
        await db.SaveChangesAsync(ct);
    }

    internal static void ValidateBrackets(IReadOnlyList<TaxBracket> brackets)
    {
        if (brackets.Count == 0)
        {
            throw new DomainException("At least one tax bracket is required.");
        }

        var ordered = brackets.OrderBy(b => b.LowerBound).ToList();
        if (ordered[0].LowerBound != 0)
        {
            throw new DomainException("The first tax bracket must start at 0.");
        }

        for (var i = 0; i < ordered.Count; i++)
        {
            var b = ordered[i];
            if (b.Rate is < 0 or > 1)
            {
                throw new DomainException("Tax rates must be between 0% and 100%.");
            }

            var isLast = i == ordered.Count - 1;
            if (isLast)
            {
                if (b.UpperBound is not null)
                {
                    throw new DomainException("The top tax bracket must not have an upper bound.");
                }

                continue;
            }

            if (b.UpperBound is not { } upper || upper <= b.LowerBound)
            {
                throw new DomainException("Each bracket except the last needs an upper bound above its lower bound.");
            }

            if (ordered[i + 1].LowerBound != upper)
            {
                throw new DomainException("Tax brackets must be contiguous (each lower bound equals the previous upper bound).");
            }
        }
    }

    private static void ValidateSetting(PayrollSetting setting)
    {
        if (setting.SocialContributionRate is < 0 or > 1 || setting.PensionRate is < 0 or > 1)
        {
            throw new DomainException("Rates must be between 0% and 100%.");
        }

        if (setting.OvertimeMultiplier < 1)
        {
            throw new DomainException("Overtime multiplier must be at least 1.");
        }

        if (setting.WeeklyOvertimeThreshold is <= 0 or > 168)
        {
            throw new DomainException("Weekly overtime threshold must be between 1 and 168 hours.");
        }

        if (setting.PayDay is < 1 or > 31)
        {
            throw new DomainException("Pay day must be between 1 and 31.");
        }
    }
}
