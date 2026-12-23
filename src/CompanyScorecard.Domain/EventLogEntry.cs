namespace CompanyScorecard.Domain;

public sealed class EventLogEntry
{
    private EventLogEntry(Guid id, Guid? tenantId, string eventType, string actor, DateTimeOffset occurredAt, string detail)
    {
        Id = id;
        TenantId = tenantId;
        EventType = eventType;
        Actor = actor;
        OccurredAt = occurredAt;
        Detail = detail;
    }

    public Guid Id { get; }
    public Guid? TenantId { get; }
    public string EventType { get; }
    public string Actor { get; }
    public DateTimeOffset OccurredAt { get; }
    public string Detail { get; }

    public static EventLogEntry SignInFailed(Guid id, string email, DateTimeOffset occurredAt) =>
        new(id, tenantId: null, "SignInFailed", email, occurredAt, "sign-in failed");

    public static EventLogEntry AuthorizationViolation(Guid id, string actor, DateTimeOffset occurredAt) =>
        new(id, tenantId: null, "AuthorizationViolation", actor, occurredAt, "organization read refused");
}
