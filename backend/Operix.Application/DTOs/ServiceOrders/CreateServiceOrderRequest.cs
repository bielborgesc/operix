using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.ServiceOrders;

public record CreateServiceOrderRequest(
    Guid ClientId,
    Guid? AssignedToId,
    [Required, StringLength(FieldLimits.Description)] string Description,
    [StringLength(FieldLimits.Notes)] string? InternalNotes,
    DateTime? ExpectedDate,
    [Required, MaxLength(FieldLimits.MaxItems)] List<ServiceItemRequest> Services,
    [Required, MaxLength(FieldLimits.MaxItems)] List<ServicePartRequest> Parts
);

public record ServiceItemRequest(
    [Required, StringLength(FieldLimits.Name)] string Name,
    [Range(FieldLimits.MinMoney, FieldLimits.MaxMoney)] decimal Price);

public record ServicePartRequest(
    [Required, StringLength(FieldLimits.Name)] string Description,
    [Range(FieldLimits.MinMoney, FieldLimits.MaxMoney)] decimal Value);
