using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payroll.Core.Domain;

namespace Payroll.Data.Configurations;

internal sealed class TimesheetConfiguration : IEntityTypeConfiguration<Timesheet>
{
    public void Configure(EntityTypeBuilder<Timesheet> builder)
    {
        builder.Property(t => t.ReviewedBy).HasMaxLength(200);
        builder.Property(t => t.RejectionReason).HasMaxLength(500);
        builder.Property(t => t.Notes).HasMaxLength(500);

        builder.HasIndex(t => new { t.EmployeeId, t.WeekStart }).IsUnique();
        builder.HasIndex(t => t.Status);

        builder.HasMany(t => t.Entries)
            .WithOne(e => e.Timesheet)
            .HasForeignKey(e => e.TimesheetId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TimesheetEntryConfiguration : IEntityTypeConfiguration<TimesheetEntry>
{
    public void Configure(EntityTypeBuilder<TimesheetEntry> builder)
    {
        builder.Property(e => e.Hours).HasPrecision(5, 2);
        builder.HasIndex(e => new { e.TimesheetId, e.WorkDate }).IsUnique();
    }
}
