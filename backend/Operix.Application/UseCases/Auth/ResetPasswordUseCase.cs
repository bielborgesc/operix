using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Auth;

public class ResetPasswordUseCase(
    IPasswordResetTokenRepository resetTokenRepo,
    IUserRepository userRepo,
    IPasswordHasher passwordHasher)
{
    public async Task ExecuteAsync(string token, string newPassword, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
            throw new BusinessException("Senha deve ter no mínimo 8 caracteres.");

        if (!newPassword.Any(char.IsDigit))
            throw new BusinessException("Senha deve conter ao menos 1 número.");

        var resetToken = await resetTokenRepo.GetByTokenAsync(token, ct);

        if (resetToken == null || !resetToken.IsValid)
            throw new BusinessException("Token inválido ou expirado.");

        var user = await userRepo.GetByIdAsync(resetToken.UserId, ct);
        if (user == null)
            throw new NotFoundException("Usuário não encontrado.");

        user.PasswordHash = passwordHasher.Hash(newPassword);
        user.FailedLoginAttempts = 0;
        user.LockoutUntil = null;
        user.UpdatedAt = DateTime.UtcNow;
        await userRepo.UpdateAsync(user, ct);

        resetToken.UsedAt = DateTime.UtcNow;
        await resetTokenRepo.UpdateAsync(resetToken, ct);
    }
}
