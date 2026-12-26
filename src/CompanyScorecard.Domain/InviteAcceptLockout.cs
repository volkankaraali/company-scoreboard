namespace CompanyScorecard.Domain;

public sealed class InviteAcceptLockout
{
    public const int FailureThreshold = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private InviteAcceptLockout(string key, int failureCount, DateTimeOffset? lockedUntil)
    {
        Key = key;
        FailureCount = failureCount;
        LockedUntil = lockedUntil;
    }

    public string Key { get; }
    public int FailureCount { get; private set; }
    public DateTimeOffset? LockedUntil { get; private set; }

    public static InviteAcceptLockout Start(string key) => new(key, 0, null);

    public static InviteAcceptLockout Restore(string key, int failureCount, DateTimeOffset? lockedUntil) =>
        new(key, failureCount, lockedUntil);

    public bool IsLocked(DateTimeOffset now) =>
        LockedUntil is { } until && now < until;

    public void RecordFailure(DateTimeOffset now)
    {
        if (IsLocked(now))
        {
            return;
        }

        if (LockedUntil is { } until && now >= until)
        {
            FailureCount = 0;
            LockedUntil = null;
        }

        FailureCount++;
        if (FailureCount >= FailureThreshold)
        {
            LockedUntil = now.Add(LockoutDuration);
        }
    }

    public void RecordSuccess()
    {
        FailureCount = 0;
        LockedUntil = null;
    }
}
