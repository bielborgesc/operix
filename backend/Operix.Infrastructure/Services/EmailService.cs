using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Operix.Application.Interfaces;

namespace Operix.Infrastructure.Services;

/// <summary>
/// Stub: no e-mail provider is configured yet, so nothing is sent. In Development the link is
/// logged at Debug level to make the flows testable locally; in any other environment neither
/// the address nor the link (which carries a secret token) ever reaches the logs.
/// </summary>
public class EmailService(ILogger<EmailService> logger, IHostEnvironment environment) : IEmailService
{
    public Task SendPasswordResetEmailAsync(string toEmail, string resetLink, CancellationToken ct = default)
    {
        LogEmail("Password reset", toEmail, resetLink);
        return Task.CompletedTask;
    }

    public Task SendInviteEmailAsync(string toEmail, string inviteLink, string companyName, CancellationToken ct = default)
    {
        LogEmail("Company invite", toEmail, inviteLink);
        return Task.CompletedTask;
    }

    private void LogEmail(string kind, string toEmail, string link)
    {
        if (environment.IsDevelopment())
        {
            logger.LogDebug("{Kind} e-mail (not sent, development only) to {Email}: {Link}", kind, toEmail, link);
            return;
        }

        logger.LogInformation("{Kind} e-mail requested; no e-mail provider is configured", kind);
    }
}
