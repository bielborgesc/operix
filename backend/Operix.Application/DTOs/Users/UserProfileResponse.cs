namespace Operix.Application.DTOs.Users;

public record UserProfileResponse(
    Guid Id,
    string Name,
    string Email,
    string? Phone,
    DateTime CreatedAt
);

public record UpdateProfileRequest(
    string Name,
    string? Phone
);

public record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword
);
