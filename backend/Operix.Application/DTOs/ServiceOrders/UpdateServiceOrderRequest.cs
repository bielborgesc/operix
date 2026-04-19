namespace Operix.Application.DTOs.ServiceOrders;

public record UpdateServiceOrderRequest(
    Guid? AssignedToId,
    string Description,
    string? InternalNotes,
    DateTime? ExpectedDate,
    List<ServiceItemRequest> Services,
    List<ServicePartRequest> Parts
);
