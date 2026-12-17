using System.ComponentModel.DataAnnotations;
using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Clients;

public record UpdateClientRequest(
    [Required, StringLength(FieldLimits.Name)] string Name,
    [EnumDataType(typeof(ClientType))] ClientType Type,
    [StringLength(FieldLimits.Document)] string? Document,
    [StringLength(FieldLimits.Phone)] string? Phone,
    [EmailAddress, StringLength(FieldLimits.Email)] string? Email,
    [StringLength(FieldLimits.ZipCode)] string? ZipCode,
    [StringLength(FieldLimits.Name)] string? Street,
    [StringLength(FieldLimits.ShortText)] string? Number,
    [StringLength(FieldLimits.Name)] string? Complement,
    [StringLength(FieldLimits.ShortText)] string? Neighborhood,
    [StringLength(FieldLimits.ShortText)] string? City,
    [StringLength(FieldLimits.State)] string? State,
    [StringLength(FieldLimits.Notes)] string? Notes
);
