namespace Operix.Application.DTOs.Sales;

public class CashRegisterMovementRequest
{
    public string Type { get; set; } = string.Empty; // "Withdrawal" or "Deposit"
    public decimal Amount { get; set; }
    public string? Notes { get; set; }
}
