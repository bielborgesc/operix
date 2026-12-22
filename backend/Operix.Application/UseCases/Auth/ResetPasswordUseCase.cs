using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Auth;

public class ResetPasswordUseCase(
    IPasswordResetTokenRepository resetTokenRepo,
    IUserRepository userRepo,
    IRefreshTokenRepository refreshTokenRepo,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork)
{
    private const string InvalidTokenMessage = "Token inválido ou expirado.";

    public async Task ExecuteAsync(string token, string newPassword, CancellationToken ct = default)
    {
        PasswordPolicy.EnsureValid(newPassword);

        var resetToken = await resetTokenRepo.GetByHashAsync(SecureToken.Hash(token ?? string.Empty), ct);
        if (resetToken is null || !resetToken.IsValid)
            throw new BusinessException(InvalidTokenMessage);

        var user = await userRepo.GetByIdAsync(resetToken.UserId, ct)
            ?? throw new BusinessException(InvalidTokenMessage);

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var now = DateTime.UtcNow;
            if (!await resetTokenRepo.TryMarkUsedAsync(resetToken.Id, now, ct))
                throw new BusinessException(InvalidTokenMessage);

            user.PasswordHash = passwordHasher.Hash(newPassword);
            user.UpdatedAt = now;
            await userRepo.UpdateAsync(user, ct);

            // Whoever had the old password may still hold a session: end all of them.
            await refreshTokenRepo.RevokeAllForUserAsync(user.Id, now, ct);
            return true;
        }, ct);
    }
}
