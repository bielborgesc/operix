using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Financial;

public class UpdateFinancialEntryUseCase(IFinancialEntryRepository repo)
{
    public async Task<FinancialEntryResponse> ExecuteAsync(
        Guid companyId, Guid id, UpdateFinancialEntryRequest request, CancellationToken ct = default)
    {
        var entry = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Lançamento não encontrado.");

        if (entry.Status == FinancialEntryStatus.Paid)
            throw new BusinessException("Lançamento já pago não pode ser editado.");

        if (string.IsNullOrWhiteSpace(request.Description))
            throw new BusinessException("Descrição é obrigatória.");
        if (string.IsNullOrWhiteSpace(request.Category))
            throw new BusinessException("Categoria é obrigatória.");
        if (request.Amount <= 0)
            throw new BusinessException("Valor deve ser maior que zero.");

        entry.Description = request.Description.Trim();
        entry.ClientId = request.ClientId;
        entry.SupplierName = request.SupplierName?.Trim();
        entry.Amount = request.Amount;
        entry.DueDate = request.DueDate.Date;
        entry.Category = request.Category.Trim();
        entry.Notes = request.Notes?.Trim();
        entry.Status = request.DueDate.Date < DateTime.UtcNow.Date
            ? FinancialEntryStatus.Overdue
            : FinancialEntryStatus.Open;

        await repo.UpdateAsync(entry, ct);
        return GetFinancialEntriesUseCase.ToResponse(entry);
    }
}
