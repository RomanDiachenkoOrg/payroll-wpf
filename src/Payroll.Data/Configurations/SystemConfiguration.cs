using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payroll.Core.Domain;

namespace Payroll.Data.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(u => u.Email).IsRequired().HasMaxLength(200);
        builder.Property(u => u.DisplayName).IsRequired().HasMaxLength(200);
        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(512);

        builder.HasIndex(u => u.Email).IsUnique();

        builder.HasOne(u => u.Employee)
            .WithMany()
            .HasForeignKey(u => u.EmployeeId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(u => u.Department)
            .WithMany()
            .HasForeignKey(u => u.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(a => a.UserEmail).IsRequired().HasMaxLength(200);
        builder.Property(a => a.Action).IsRequired().HasMaxLength(50);
        builder.Property(a => a.EntityType).IsRequired().HasMaxLength(50);
        builder.Property(a => a.Details).HasMaxLength(1000);

        builder.HasIndex(a => a.Timestamp);
    }
}

internal sealed class TaxBracketConfiguration : IEntityTypeConfiguration<TaxBracket>
{
    public void Configure(EntityTypeBuilder<TaxBracket> builder)
    {
        builder.Property(b => b.Rate).HasPrecision(5, 4);
        builder.HasIndex(b => b.SortOrder);
    }
}

internal sealed class PayrollSettingConfiguration : IEntityTypeConfiguration<PayrollSetting>
{
    public void Configure(EntityTypeBuilder<PayrollSetting> builder)
    {
        builder.Property(s => s.SocialContributionRate).HasPrecision(5, 4);
        builder.Property(s => s.PensionRate).HasPrecision(5, 4);
        builder.Property(s => s.OvertimeMultiplier).HasPrecision(5, 2);
        builder.Property(s => s.WeeklyOvertimeThreshold).HasPrecision(5, 2);
        builder.Property(s => s.Currency).IsRequired().HasMaxLength(3);
    }
}
