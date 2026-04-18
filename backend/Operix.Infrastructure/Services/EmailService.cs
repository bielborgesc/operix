using Microsoft.Extensions.Logging;
using Operix.Application.Interfaces;

namespace Operix.Infrastructure.Services;

public class EmailService(ILogger<EmailService> logger) : IEmailService
{
    public Task SendPasswordResetEmailAsync(string toEmail, string resetLink, CancellationToken ct = default)
    {
        logger.LogInformation("Password reset email to {Email}: {Link}", toEmail, resetLink);
        return Task.CompletedTask;
    }

    public Task SendInviteEmailAsync(string toEmail, string inviteLink, string companyName, CancellationToken ct = default)
    {
        logger.LogInformation("Invite email to {Email} for {Company}: {Link}", toEmail, companyName, inviteLink);
        return Task.CompletedTask;
    }
}
