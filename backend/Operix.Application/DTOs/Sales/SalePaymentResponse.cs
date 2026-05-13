namespace Operix.Application.DTOs.Sales;

public class SalePaymentResponse
{
    public Guid Id { get; set; }
    public string Method { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
