using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Members;

public record InviteMemberRequest(string Email, CompanyRole Role);
