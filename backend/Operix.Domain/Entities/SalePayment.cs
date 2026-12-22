using Operix.Domain.Enums;

namespace Operix.Domain.Entities;

public class SalePayment
{
    public Guid Id { get; set; }
    public Guid SaleId { get; set; }
    public PaymentMethod Method { get; set; }
    public decimal Amount { get; set; }

    public Sale Sale { get; set; } = null!;
}
