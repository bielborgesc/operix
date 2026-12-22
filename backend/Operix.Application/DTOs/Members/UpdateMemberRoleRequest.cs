using System.ComponentModel.DataAnnotations;
using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Members;

public record UpdateMemberRoleRequest([EnumDataType(typeof(CompanyRole))] CompanyRole Role);
