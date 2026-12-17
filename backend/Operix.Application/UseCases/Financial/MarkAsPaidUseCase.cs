using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Financial;

public class MarkAsPaidUseCase(IFinancialEntryRepository repo, IUnitOfWork unitOfWork)
{
    public async Task<FinancialEntryResponse> ExecuteAsync(
        Guid companyId, Guid id, MarkAsPaidRequest? request = null, CancellationToken ct = default)
    {
        var entry = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Lançamento não encontrado.");

        var previousStatus = entry.Status;
        var remainder = entry.Pay(request?.PaidAmount, DateTime.UtcNow);

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (!await repo.TrySavePaymentAsync(entry, previousStatus, ct))
                throw new ConflictException("O lançamento foi alterado por outra pessoa. Atualize a página e tente novamente.");

            if (remainder is not null)
                await repo.AddAsync(remainder, ct);

            return true;
        }, ct);

        return GetFinancialEntriesUseCase.ToResponse(entry);
    }
}
