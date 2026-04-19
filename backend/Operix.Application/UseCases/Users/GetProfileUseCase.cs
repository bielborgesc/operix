using Operix.Application.DTOs.Users;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Users;

public class GetProfileUseCase(IUserRepository userRepo)
{
    public async Task<UserProfileResponse> ExecuteAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await userRepo.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        return new UserProfileResponse(user.Id, user.Name, user.Email, user.Phone, user.CreatedAt);
    }
}
