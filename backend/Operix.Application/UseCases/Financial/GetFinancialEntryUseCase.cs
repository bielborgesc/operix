using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Financial;

public class GetFinancialEntryUseCase(IFinancialEntryRepository repo)
{
    public async Task<FinancialEntryResponse> ExecuteAsync(Guid companyId, Guid id, CancellationToken ct = default)
    {
        var entry = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Lançamento não encontrado.");

        return GetFinancialEntriesUseCase.ToResponse(entry);
    }
}
