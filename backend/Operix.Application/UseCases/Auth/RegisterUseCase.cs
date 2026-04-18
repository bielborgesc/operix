using Operix.Application.DTOs.Auth;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Auth;

public class RegisterUseCase(
    IUserRepository userRepo,
    IRefreshTokenRepository refreshTokenRepo,
    IJwtService jwtService,
    IPasswordHasher passwordHasher)
{
    public async Task<AuthResponse> ExecuteAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new BusinessException("Nome é obrigatório.");

        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
            throw new BusinessException("E-mail inválido.");

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            throw new BusinessException("Senha deve ter no mínimo 8 caracteres.");

        if (!request.Password.Any(char.IsDigit))
            throw new BusinessException("Senha deve conter ao menos 1 número.");

        var existing = await userRepo.GetByEmailAsync(request.Email, ct);
        if (existing != null)
            throw new BusinessException("E-mail já está em uso.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHasher.Hash(request.Password),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await userRepo.AddAsync(user, ct);

        var accessToken = jwtService.GenerateAccessToken(user);
        var rawRefresh = jwtService.GenerateRefreshToken();

        await refreshTokenRepo.AddAsync(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Token = rawRefresh,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow
        }, ct);

        return new AuthResponse(accessToken, rawRefresh, user.Id, user.Name, user.Email);
    }
}
