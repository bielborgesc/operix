using System.ComponentModel.DataAnnotations;
using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Members;

public record InviteMemberRequest(
    [Required, EmailAddress, StringLength(FieldLimits.Email)] string Email,
    [EnumDataType(typeof(CompanyRole))] CompanyRole Role);
