using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Members;

public record MemberResponse(
    Guid Id,
    Guid? UserId,
    string UserName,
    string UserEmail,
    CompanyRole Role,
    MemberStatus Status,
    DateTime? JoinedAt,
    DateTime CreatedAt
);
