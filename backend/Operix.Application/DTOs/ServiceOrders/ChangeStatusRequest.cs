using System.ComponentModel.DataAnnotations;
using Operix.Domain.Enums;

namespace Operix.Application.DTOs.ServiceOrders;

public record ChangeStatusRequest([EnumDataType(typeof(ServiceOrderStatus))] ServiceOrderStatus Status);
