namespace Operix.Application.DTOs.Sales;

public class SalePaymentRequest
{
    public string Method { get; set; } = string.Empty; // "Cash", "CreditCard", "DebitCard", "Pix"
    public decimal Amount { get; set; }
}
