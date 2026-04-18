using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Application.UseCases.Auth;

public class ForgotPasswordUseCase(
    IUserRepository userRepo,
    IPasswordResetTokenRepository resetTokenRepo,
    IEmailService emailService)
{
    public async Task ExecuteAsync(string email, string baseUrl, CancellationToken ct = default)
    {
        var user = await userRepo.GetByEmailAsync(email.Trim().ToLowerInvariant(), ct);

        // Não revelamos se o e-mail existe ou não (segurança)
        if (user == null) return;

        await resetTokenRepo.InvalidateAllForUserAsync(user.Id, ct);

        var rawToken = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");

        await resetTokenRepo.AddAsync(new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Token = rawToken,
            ExpiresAt = DateTime.UtcNow.AddHours(2),
            CreatedAt = DateTime.UtcNow
        }, ct);

        var resetLink = $"{baseUrl}/reset-password?token={rawToken}";
        await emailService.SendPasswordResetEmailAsync(user.Email, resetLink, ct);
    }
}
