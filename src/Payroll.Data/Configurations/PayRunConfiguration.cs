using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payroll.Core.Domain;

namespace Payroll.Data.Configurations;

internal sealed class PayRunConfiguration : IEntityTypeConfiguration<PayRun>
{
    public void Configure(EntityTypeBuilder<PayRun> builder)
    {
        builder.Property(r => r.CreatedBy).HasMaxLength(200);
        builder.Property(r => r.ApprovedBy).HasMaxLength(200);

        builder.HasIndex(r => r.PeriodStart).IsUnique();

        builder.HasMany(r => r.Payslips)
            .WithOne(p => p.PayRun)
            .HasForeignKey(p => p.PayRunId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PayslipConfiguration : IEntityTypeConfiguration<Payslip>
{
    public void Configure(EntityTypeBuilder<Payslip> builder)
    {
        builder.HasOne(p => p.Employee)
            .WithMany()
            .HasForeignKey(p => p.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(p => p.RegularHours).HasPrecision(7, 2);
        builder.Property(p => p.OvertimeHours).HasPrecision(7, 2);

        builder.HasIndex(p => new { p.PayRunId, p.EmployeeId }).IsUnique();
    }
}
