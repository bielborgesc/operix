namespace Operix.Domain.Entities;

public class ServiceOrderService
{
    public Guid Id { get; set; }
    public Guid ServiceOrderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = null!;
}
