using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Sales;

public record CloseCashRegisterRequest([Range(FieldLimits.MinMoney, FieldLimits.MaxMoney)] decimal ClosingAmount);
