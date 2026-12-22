using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.ServiceOrders;

public record UpdateServiceOrderRequest(
    Guid? AssignedToId,
    [Required, StringLength(FieldLimits.Description)] string Description,
    [StringLength(FieldLimits.Notes)] string? InternalNotes,
    DateTime? ExpectedDate,
    [Required, MaxLength(FieldLimits.MaxItems)] List<ServiceItemRequest> Services,
    [Required, MaxLength(FieldLimits.MaxItems)] List<ServicePartRequest> Parts
);
