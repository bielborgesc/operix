namespace Operix.Application.DTOs.Auth;

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    Guid UserId,
    string UserName,
    string UserEmail
);
