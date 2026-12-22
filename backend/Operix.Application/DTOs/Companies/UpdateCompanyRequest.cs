using System.ComponentModel.DataAnnotations;
using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Companies;

public record UpdateCompanyRequest(
    [Required, StringLength(FieldLimits.Name)] string Name,
    [StringLength(FieldLimits.Name)] string? TradeName,
    [StringLength(FieldLimits.Document)] string? Document,
    [Required, StringLength(FieldLimits.ShortText)] string Segment,
    [Required, StringLength(FieldLimits.Phone)] string Phone,
    [EmailAddress, StringLength(FieldLimits.Email)] string? Email,
    [StringLength(FieldLimits.LogoDataUrl)] string? LogoUrl,
    [EnumDataType(typeof(BusinessType))] BusinessType? BusinessType,
    [StringLength(FieldLimits.ZipCode)] string? ZipCode,
    [StringLength(FieldLimits.Name)] string? Street,
    [StringLength(FieldLimits.ShortText)] string? Number,
    [StringLength(FieldLimits.Name)] string? Complement,
    [StringLength(FieldLimits.ShortText)] string? Neighborhood,
    [StringLength(FieldLimits.ShortText)] string? City,
    [StringLength(FieldLimits.State)] string? State
);
