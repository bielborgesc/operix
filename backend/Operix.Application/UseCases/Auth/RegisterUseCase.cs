using Operix.Application.DTOs.Auth;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Auth;

public class RegisterUseCase(
    IUserRepository userRepo,
    IPasswordHasher passwordHasher,
    AuthTokenIssuer tokenIssuer)
{
    public async Task<AuthResponse> ExecuteAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new BusinessException("Nome é obrigatório.");

        var email = EmailNormalizer.Normalize(request.Email);
        PasswordPolicy.EnsureValid(request.Password);

        if (await userRepo.GetByEmailAsync(email, ct) is not null)
            throw new BusinessException("E-mail já está em uso.");

        var now = DateTime.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Email = email,
            PasswordHash = passwordHasher.Hash(request.Password),
            CreatedAt = now,
            UpdatedAt = now
        };

        await userRepo.AddAsync(user, ct);
        return await tokenIssuer.IssueAsync(user, ct: ct);
    }
}
