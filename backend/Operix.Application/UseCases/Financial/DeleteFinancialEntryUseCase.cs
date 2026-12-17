using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Financial;

public class DeleteFinancialEntryUseCase(IFinancialEntryRepository repo)
{
    public async Task ExecuteAsync(Guid companyId, Guid id, CancellationToken ct = default)
    {
        var entry = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Lançamento não encontrado.");

        entry.EnsureEditable();
        await repo.DeleteAsync(entry, ct);
    }
}
