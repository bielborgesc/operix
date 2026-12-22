using Operix.Domain.Common;
using Operix.Domain.Exceptions;

namespace Operix.Domain.Entities;

public class ServiceOrderPart
{
    public Guid Id { get; set; }
    public Guid ServiceOrderId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Value { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = null!;

    public static ServiceOrderPart Create(string description, decimal value)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new BusinessException("Descrição da peça é obrigatória.");
        Money.EnsureValidAmount(value, "Valor da peça");

        return new ServiceOrderPart { Id = Guid.NewGuid(), Description = description.Trim(), Value = Money.Round(value) };
    }
}
