using System.ComponentModel.DataAnnotations;
using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Sales;

/// <summary>Type is "Withdrawal" (sangria) or "Deposit" (suprimento).</summary>
public record CashRegisterMovementRequest(
    [EnumDataType(typeof(CashRegisterMovementType))] CashRegisterMovementType Type,
    [Range(FieldLimits.MinPositiveMoney, FieldLimits.MaxMoney)] decimal Amount,
    [StringLength(FieldLimits.Description)] string? Notes
);
