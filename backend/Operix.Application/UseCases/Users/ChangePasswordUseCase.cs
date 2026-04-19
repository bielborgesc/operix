using Operix.Application.DTOs.Users;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Users;

public class ChangePasswordUseCase(IUserRepository userRepo, IPasswordHasher hasher)
{
    public async Task ExecuteAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await userRepo.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        if (!hasher.Verify(request.CurrentPassword, user.PasswordHash))
            throw new BusinessException("Senha atual incorreta.");

        if (request.NewPassword.Length < 8 || !request.NewPassword.Any(char.IsDigit))
            throw new BusinessException("A nova senha deve ter ao menos 8 caracteres e 1 número.");

        user.PasswordHash = hasher.Hash(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;

        await userRepo.UpdateAsync(user, ct);
    }
}
