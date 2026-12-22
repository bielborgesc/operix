using Operix.Application.Interfaces;
using Operix.Domain.Common;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Financial;

internal static class FinancialEntryValidation
{
    public static async Task ValidateAsync(
        string description, string category, decimal amount, DateTime dueDate, Guid? clientId, Guid companyId,
        IClientRepository clientRepo, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new BusinessException("Descrição é obrigatória.");
        if (string.IsNullOrWhiteSpace(category))
            throw new BusinessException("Categoria é obrigatória.");
        if (amount <= 0)
            throw new BusinessException("Valor deve ser maior que zero.");
        Money.EnsureValidAmount(amount, "Valor");
        FinancialEntry.EnsureValidDueDate(dueDate, DateTime.UtcNow);

        // A client from another company must never be linked, even by guessing its id.
        if (clientId.HasValue && await clientRepo.GetByIdAsync(clientId.Value, companyId, ct) is null)
            throw new NotFoundException("Cliente não encontrado.");
    }
}
