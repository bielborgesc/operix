using Operix.Application.DTOs.Quotes;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Quotes;

public class GetQuoteUseCase(IQuoteRepository repo)
{
    public async Task<QuoteResponse> ExecuteAsync(Guid companyId, Guid id, CancellationToken ct = default)
    {
        var quote = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Orçamento não encontrado.");

        return GetQuotesUseCase.ToResponse(quote);
    }
}
