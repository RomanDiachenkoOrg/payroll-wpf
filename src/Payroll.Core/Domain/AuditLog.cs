namespace Payroll.Core.Domain;

public class AuditLog
{
    public long Id { get; set; }

    public DateTime Timestamp { get; set; }

    public string UserEmail { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string EntityType { get; set; } = string.Empty;

    public int? EntityId { get; set; }

    public string? Details { get; set; }
}
