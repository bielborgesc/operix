using System.Collections.Concurrent;
using Operix.Application.Interfaces;

namespace Operix.Tests.Integration;

/// <summary>Keeps the links the API would send, so the tests can follow them.</summary>
public class CapturingEmailService : IEmailService
{
    private readonly ConcurrentDictionary<string, string> _lastLinkByEmail = new();

    public Task SendPasswordResetEmailAsync(string toEmail, string resetLink, CancellationToken ct = default)
    {
        _lastLinkByEmail[toEmail] = resetLink;
        return Task.CompletedTask;
    }

    public Task SendInviteEmailAsync(string toEmail, string inviteLink, string companyName, CancellationToken ct = default)
    {
        _lastLinkByEmail[toEmail] = inviteLink;
        return Task.CompletedTask;
    }

    public string LastLinkTo(string email) => _lastLinkByEmail[email];

    public string LastTokenTo(string email) => new Uri(LastLinkTo(email)).Query.Split("token=")[1];
}
