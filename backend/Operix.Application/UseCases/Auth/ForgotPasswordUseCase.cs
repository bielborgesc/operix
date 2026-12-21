using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Application.UseCases.Auth;

public class ForgotPasswordUseCase(
    IUserRepository userRepo,
    IPasswordResetTokenRepository resetTokenRepo,
    IEmailService emailService,
    ILinkBuilder linkBuilder,
    IAttemptLimiter attemptLimiter)
{
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(2);

    public async Task ExecuteAsync(string email, CancellationToken ct = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        // Over the limit nothing is sent, but the answer stays the same, so the limit cannot be used
        // to learn anything about the account; it only stops someone from flooding an inbox.
        if (attemptLimiter.RetryAfter(AttemptKind.PasswordResetRequest, normalizedEmail) is not null)
            return;
        attemptLimiter.Register(AttemptKind.PasswordResetRequest, normalizedEmail);

        var user = await userRepo.GetByEmailAsync(normalizedEmail, ct);

        // The answer is the same whether or not the e-mail exists, so it cannot be used to discover accounts.
        if (user is null) return;

        var now = DateTime.UtcNow;
        await resetTokenRepo.InvalidateAllForUserAsync(user.Id, now, ct);

        var rawToken = SecureToken.Generate();
        await resetTokenRepo.AddAsync(new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = SecureToken.Hash(rawToken),
            ExpiresAt = now.Add(TokenLifetime),
            CreatedAt = now
        }, ct);

        await emailService.SendPasswordResetEmailAsync(user.Email, linkBuilder.PasswordResetLink(rawToken), ct);
    }
}
