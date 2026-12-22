using Operix.Domain.Enums;

namespace Operix.Application.DTOs.ServiceOrders;

public record ServiceOrderResponse(
    Guid Id,
    string Number,
    Guid ClientId,
    string ClientName,
    Guid? AssignedToId,
    string? AssignedToName,
    string Description,
    string? InternalNotes,
    DateTime? ExpectedDate,
    DateTime? ClosedAt,
    decimal TotalValue,
    ServiceOrderStatus Status,
    List<ServiceItemDto> Services,
    List<ServicePartDto> Parts,
    List<StatusHistoryDto> StatusHistory,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    decimal DiscountAmount
);

public record ServiceItemDto(Guid Id, string Name, decimal Price);
public record ServicePartDto(Guid Id, string Description, decimal Value);
public record StatusHistoryDto(ServiceOrderStatus Status, string ChangedBy, DateTime ChangedAt);
