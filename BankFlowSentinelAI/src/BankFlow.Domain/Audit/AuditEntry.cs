namespace BankFlow.Domain.Audit;

/// <summary>An append-only record of who did what. The DbContext refuses to update or delete these.</summary>
public class AuditEntry
{
    public long Id { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public string Actor { get; private set; }
    public string Action { get; private set; }
    public string EntityType { get; private set; }
    public string EntityId { get; private set; }
    public string Details { get; private set; }

    // Reserved for EF Core materialization — never call directly.
    private AuditEntry()
    {
        Actor = Action = EntityType = EntityId = Details = string.Empty;
    }

    public AuditEntry(string actor, string action, string entityType, string entityId, string details, DateTime occurredAtUtc)
    {
        Actor = actor;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        Details = details;
        OccurredAtUtc = occurredAtUtc;
    }
}
