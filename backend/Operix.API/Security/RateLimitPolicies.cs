namespace Operix.API.Security;

public static class RateLimitPolicies
{
    /// <summary>Per-IP limit on sign-in, sign-up and password recovery, to slow down guessing.</summary>
    public const string Auth = "auth";
}
