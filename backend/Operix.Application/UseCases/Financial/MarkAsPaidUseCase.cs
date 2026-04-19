using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Financial;

public class MarkAsPaidUseCase(IFinancialEntryRepository repo)
{
    public async Task<FinancialEntryResponse> ExecuteAsync(Guid companyId, Guid id, CancellationToken ct = default)
    {
        var entry = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Lançamento não encontrado.");

        if (entry.Status == FinancialEntryStatus.Paid)
            throw new BusinessException("Lançamento já está marcado como pago.");

        entry.Status = FinancialEntryStatus.Paid;
        entry.PaidAt = DateTime.UtcNow;

        await repo.UpdateAsync(entry, ct);
        return GetFinancialEntriesUseCase.ToResponse(entry);
    }
}
