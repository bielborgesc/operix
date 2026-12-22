namespace Operix.Application.Interfaces;

public enum AttemptKind
{
    FailedLogin,
    PasswordResetRequest
}

/// <summary>
/// Counts attempts per e-mail, on top of the per-IP limit, so an attacker spreading requests
/// over many IPs still cannot guess one account's password or flood its inbox.
/// </summary>
public interface IAttemptLimiter
{
    /// <summary>How long the caller must wait, or null when the e-mail is not blocked.</summary>
    TimeSpan? RetryAfter(AttemptKind kind, string email);

    void Register(AttemptKind kind, string email);
}
