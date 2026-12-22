using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Domain.Common;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Application.UseCases.Financial;

public class CreateFinancialEntryUseCase(IFinancialEntryRepository repo, IClientRepository clientRepo)
{
    public async Task<FinancialEntryResponse> ExecuteAsync(
        Guid companyId, CreateFinancialEntryRequest request, CancellationToken ct = default)
    {
        await FinancialEntryValidation.ValidateAsync(
            request.Description, request.Category, request.Amount, request.DueDate, request.ClientId, companyId, clientRepo, ct);

        var now = DateTime.UtcNow;
        var entry = new FinancialEntry
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Type = request.Type,
            Description = request.Description.Trim(),
            ClientId = request.ClientId,
            SupplierName = request.SupplierName?.Trim(),
            Amount = Money.Round(request.Amount),
            DueDate = request.DueDate.Date,
            Category = request.Category.Trim(),
            Notes = request.Notes?.Trim(),
            Status = FinancialEntry.StatusForDueDate(request.DueDate, now),
            Origin = FinancialEntryOrigin.Manual,
            CreatedAt = now
        };

        await repo.AddAsync(entry, ct);
        var saved = await repo.GetByIdAsync(entry.Id, companyId, ct) ?? entry;
        return GetFinancialEntriesUseCase.ToResponse(saved);
    }
}
