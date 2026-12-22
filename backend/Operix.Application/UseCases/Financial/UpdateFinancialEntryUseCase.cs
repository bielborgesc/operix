using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Domain.Common;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Financial;

public class UpdateFinancialEntryUseCase(IFinancialEntryRepository repo, IClientRepository clientRepo)
{
    public async Task<FinancialEntryResponse> ExecuteAsync(
        Guid companyId, Guid id, UpdateFinancialEntryRequest request, CancellationToken ct = default)
    {
        var entry = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Lançamento não encontrado.");

        entry.EnsureEditable();
        await FinancialEntryValidation.ValidateAsync(
            request.Description, request.Category, request.Amount, request.DueDate, request.ClientId, companyId, clientRepo, ct);

        entry.Description = request.Description.Trim();
        entry.ClientId = request.ClientId;
        entry.SupplierName = request.SupplierName?.Trim();
        entry.Amount = Money.Round(request.Amount);
        entry.DueDate = request.DueDate.Date;
        entry.Category = request.Category.Trim();
        entry.Notes = request.Notes?.Trim();
        entry.Status = FinancialEntry.StatusForDueDate(request.DueDate, DateTime.UtcNow);

        await repo.UpdateAsync(entry, ct);
        var saved = await repo.GetByIdAsync(entry.Id, companyId, ct) ?? entry;
        return GetFinancialEntriesUseCase.ToResponse(saved);
    }
}
