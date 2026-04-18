namespace Operix.Application.Interfaces;

public interface IEmailService
{
    Task SendPasswordResetEmailAsync(string toEmail, string resetLink, CancellationToken ct = default);
    Task SendInviteEmailAsync(string toEmail, string inviteLink, string companyName, CancellationToken ct = default);
}
