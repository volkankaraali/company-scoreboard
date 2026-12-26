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

    public static EventLogEntry InvitationCreated(Guid id, Guid tenantId, string actor, DateTimeOffset occurredAt) =>
        new(id, tenantId, "InvitationCreated", actor, occurredAt, "invitation created");

    public static EventLogEntry InvitationAccepted(Guid id, Guid tenantId, string actor, DateTimeOffset occurredAt) =>
        new(id, tenantId, "InvitationAccepted", actor, occurredAt, "invitation accepted");

    public static EventLogEntry InvitationRevoked(Guid id, Guid tenantId, string actor, DateTimeOffset occurredAt) =>
        new(id, tenantId, "InvitationRevoked", actor, occurredAt, "invitation revoked");

    public static EventLogEntry MemberRoleChanged(Guid id, Guid tenantId, string actor, DateTimeOffset occurredAt) =>
        new(id, tenantId, "MemberRoleChanged", actor, occurredAt, "member role changed");

    public static EventLogEntry MemberActionRefused(Guid id, string actor, DateTimeOffset occurredAt) =>
        new(id, tenantId: null, "AuthorizationViolation", actor, occurredAt, "member or invite action refused");

    public static EventLogEntry InvitationActionRefused(Guid id, DateTimeOffset occurredAt) =>
        new(id, tenantId: null, "InvitationActionRefused", "anonymous", occurredAt, "invitation action refused");
}
