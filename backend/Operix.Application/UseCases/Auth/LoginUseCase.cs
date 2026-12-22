using Operix.Application.Common;
using Operix.Application.DTOs.Auth;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Auth;

public class LoginUseCase(
    IUserRepository userRepo,
    IPasswordHasher passwordHasher,
    AuthTokenIssuer tokenIssuer,
    IAttemptLimiter attemptLimiter)
{
    public const string InvalidCredentialsMessage = "E-mail ou senha incorretos.";
    public const string TooManyAttemptsMessage = "Muitas tentativas com este e-mail. Aguarde alguns minutos e tente novamente.";

    // BCrypt hash of a random throwaway value. Verifying against it when the e-mail does not exist
    // makes both answers take the same time, so response time does not reveal which e-mails exist.
    private const string DummyPasswordHash = "$2a$11$K3g6XpV7wL4mQ9sT2uY5eOq8rN1cJ0bH6dF4gA7kE2iM9pS3vW5yC";

    public async Task<AuthResponse> ExecuteAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (attemptLimiter.RetryAfter(AttemptKind.FailedLogin, email) is { } wait)
            throw new TooManyAttemptsException(TooManyAttemptsMessage, wait);

        var user = await userRepo.GetByEmailAsync(email, ct);

        var passwordMatches = passwordHasher.Verify(request.Password ?? string.Empty, user?.PasswordHash ?? DummyPasswordHash);
        if (user is null || !passwordMatches)
        {
            // Only failures count, so a user who types the password right is never slowed down.
            attemptLimiter.Register(AttemptKind.FailedLogin, email);
            throw new BusinessException(InvalidCredentialsMessage);
        }

        return await tokenIssuer.IssueAsync(user, ct: ct);
    }
}
