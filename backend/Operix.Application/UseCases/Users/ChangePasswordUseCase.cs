using Operix.Application.DTOs.Auth;
using Operix.Application.DTOs.Users;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Users;

public class ChangePasswordUseCase(
    IUserRepository userRepo,
    IRefreshTokenRepository refreshTokenRepo,
    IPasswordHasher hasher,
    AuthTokenIssuer tokenIssuer,
    IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Changes the password, ends every other session and returns new tokens for the current one.
    /// </summary>
    public async Task<AuthResponse> ExecuteAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await userRepo.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        if (!hasher.Verify(request.CurrentPassword, user.PasswordHash))
            throw new BusinessException("Senha atual incorreta.");

        PasswordPolicy.EnsureValid(request.NewPassword);

        return await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var now = DateTime.UtcNow;
            user.PasswordHash = hasher.Hash(request.NewPassword);
            user.UpdatedAt = now;
            await userRepo.UpdateAsync(user, ct);

            await refreshTokenRepo.RevokeAllForUserAsync(user.Id, now, ct);
            return await tokenIssuer.IssueAsync(user, ct: ct);
        }, ct);
    }
}
