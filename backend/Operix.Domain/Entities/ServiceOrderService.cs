using Operix.Domain.Common;
using Operix.Domain.Exceptions;

namespace Operix.Domain.Entities;

public class ServiceOrderService
{
    public Guid Id { get; set; }
    public Guid ServiceOrderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = null!;

    public static ServiceOrderService Create(string name, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessException("Nome do serviço é obrigatório.");
        Money.EnsureValidAmount(price, "Preço do serviço");

        return new ServiceOrderService { Id = Guid.NewGuid(), Name = name.Trim(), Price = Money.Round(price) };
    }
}
