namespace Operix.Application.DTOs.ServiceOrders;

public record CreateServiceOrderRequest(
    Guid ClientId,
    Guid? AssignedToId,
    string Description,
    string? InternalNotes,
    DateTime? ExpectedDate,
    List<ServiceItemRequest> Services,
    List<ServicePartRequest> Parts
);

public record ServiceItemRequest(string Name, decimal Price);
public record ServicePartRequest(string Description, decimal Value);
