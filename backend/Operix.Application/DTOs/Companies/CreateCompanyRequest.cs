using System.ComponentModel.DataAnnotations;
using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Companies;

public record CreateCompanyRequest(
    [Required, StringLength(FieldLimits.Name)] string Name,
    [Required, StringLength(FieldLimits.ShortText)] string Segment,
    [Required, StringLength(FieldLimits.Phone)] string Phone,
    [EnumDataType(typeof(BusinessType))] BusinessType BusinessType = BusinessType.ServiceOnly);
