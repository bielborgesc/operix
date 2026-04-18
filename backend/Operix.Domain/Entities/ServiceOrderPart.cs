namespace Operix.Domain.Entities;

public class ServiceOrderPart
{
    public Guid Id { get; set; }
    public Guid ServiceOrderId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Value { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = null!;
}
