using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Quotes;

public class DeleteQuoteUseCase(IQuoteRepository repo)
{
    public async Task ExecuteAsync(Guid companyId, Guid id, CancellationToken ct = default)
    {
        var quote = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Orçamento não encontrado.");

        if (quote.Status != QuoteStatus.Draft)
            throw new BusinessException("Apenas orçamentos em Rascunho podem ser excluídos.");

        await repo.DeleteAsync(quote, ct);
    }
}
