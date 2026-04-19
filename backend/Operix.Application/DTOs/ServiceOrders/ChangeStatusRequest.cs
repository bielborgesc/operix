using Operix.Domain.Enums;

namespace Operix.Application.DTOs.ServiceOrders;

public record ChangeStatusRequest(ServiceOrderStatus Status);
