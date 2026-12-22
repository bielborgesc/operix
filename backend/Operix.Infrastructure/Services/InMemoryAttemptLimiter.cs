using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Operix.Application.Interfaces;

namespace Operix.Infrastructure.Services;

public class AttemptLimitOptions
{
    public const string SectionName = "RateLimiting";

    public int FailedLoginsPerEmail { get; set; } = 10;
    public int PasswordResetsPerEmail { get; set; } = 3;
    public int EmailWindowMinutes { get; set; } = 15;
}

/// <summary>
/// Fixed-window counters kept in memory. Enough for a single API instance; several instances would
/// need a shared store. Keys are SHA-256 hashes, so no e-mail address is kept in memory.
/// </summary>
public class InMemoryAttemptLimiter(IOptions<AttemptLimitOptions> options, TimeProvider clock) : IAttemptLimiter
{
    // Expired windows are dropped once the table grows past this size, so memory stays bounded.
    private const int PurgeThreshold = 10_000;

    private readonly AttemptLimitOptions _options = options.Value;
    private readonly ConcurrentDictionary<string, Window> _windows = new();

    private sealed record Window(DateTimeOffset Start, int Count);

    public TimeSpan? RetryAfter(AttemptKind kind, string email)
    {
        var now = clock.GetUtcNow();
        if (!_windows.TryGetValue(KeyFor(kind, email), out var window) || IsExpired(window, now))
            return null;

        return window.Count >= LimitFor(kind) ? window.Start + WindowLength - now : null;
    }

    public void Register(AttemptKind kind, string email)
    {
        var now = clock.GetUtcNow();
        _windows.AddOrUpdate(KeyFor(kind, email),
            _ => new Window(now, 1),
            (_, window) => IsExpired(window, now) ? new Window(now, 1) : window with { Count = window.Count + 1 });

        if (_windows.Count > PurgeThreshold)
            PurgeExpired(now);
    }

    private TimeSpan WindowLength => TimeSpan.FromMinutes(_options.EmailWindowMinutes);

    private bool IsExpired(Window window, DateTimeOffset now) => now >= window.Start + WindowLength;

    private int LimitFor(AttemptKind kind) => kind switch
    {
        AttemptKind.FailedLogin => _options.FailedLoginsPerEmail,
        AttemptKind.PasswordResetRequest => _options.PasswordResetsPerEmail,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private void PurgeExpired(DateTimeOffset now)
    {
        foreach (var (key, window) in _windows)
            if (IsExpired(window, now))
                _windows.TryRemove(key, out _);
    }

    private static string KeyFor(AttemptKind kind, string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
        return $"{kind}:{hash}";
    }
}
