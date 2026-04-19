using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Financial;

public class CreateFinancialEntryUseCase(IFinancialEntryRepository repo)
{
    public async Task<FinancialEntryResponse> ExecuteAsync(
        Guid companyId, CreateFinancialEntryRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new BusinessException("Descrição é obrigatória.");
        if (string.IsNullOrWhiteSpace(request.Category))
            throw new BusinessException("Categoria é obrigatória.");
        if (request.Amount <= 0)
            throw new BusinessException("Valor deve ser maior que zero.");

        var entry = new FinancialEntry
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Type = request.Type,
            Description = request.Description.Trim(),
            ClientId = request.ClientId,
            SupplierName = request.SupplierName?.Trim(),
            Amount = request.Amount,
            DueDate = request.DueDate.Date,
            Category = request.Category.Trim(),
            Notes = request.Notes?.Trim(),
            Status = request.DueDate.Date < DateTime.UtcNow.Date
                ? FinancialEntryStatus.Overdue
                : FinancialEntryStatus.Open,
            Origin = FinancialEntryOrigin.Manual,
            CreatedAt = DateTime.UtcNow
        };

        await repo.AddAsync(entry, ct);
        return GetFinancialEntriesUseCase.ToResponse(entry);
    }
}
