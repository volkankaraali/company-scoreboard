namespace CompanyScorecard.Domain;

public sealed class SignInLockout
{
    public const int FailureThreshold = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private SignInLockout(string email, int failureCount, DateTimeOffset? lockedUntil)
    {
        Email = email;
        FailureCount = failureCount;
        LockedUntil = lockedUntil;
    }

    public string Email { get; }
    public int FailureCount { get; private set; }
    public DateTimeOffset? LockedUntil { get; private set; }

    public static SignInLockout Start(string email) => new(email, 0, null);

    public static SignInLockout Restore(string email, int failureCount, DateTimeOffset? lockedUntil) =>
        new(email, failureCount, lockedUntil);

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
