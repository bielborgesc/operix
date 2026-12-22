namespace Operix.Application.Common;

/// <summary>Turned into 429 with a Retry-After header by the API.</summary>
public class TooManyAttemptsException(string message, TimeSpan retryAfter) : Exception(message)
{
    public TimeSpan RetryAfter { get; } = retryAfter;
}
