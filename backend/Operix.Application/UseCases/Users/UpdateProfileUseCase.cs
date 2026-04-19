using Operix.Application.DTOs.Users;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Users;

public class UpdateProfileUseCase(IUserRepository userRepo)
{
    public async Task<UserProfileResponse> ExecuteAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct = default)
    {
        var user = await userRepo.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new BusinessException("Nome é obrigatório.");

        user.Name = request.Name.Trim();
        user.Phone = request.Phone?.Trim();
        user.UpdatedAt = DateTime.UtcNow;

        await userRepo.UpdateAsync(user, ct);
        return new UserProfileResponse(user.Id, user.Name, user.Email, user.Phone, user.CreatedAt);
    }
}
