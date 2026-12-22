using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Sales;

public record OpenCashRegisterRequest([Range(FieldLimits.MinMoney, FieldLimits.MaxMoney)] decimal OpeningAmount);
