using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Quotes;

public class GenerateQuotePdfUseCase(IQuoteRepository repo, IQuotePdfService pdfService)
{
    public async Task<byte[]> ExecuteAsync(Guid companyId, Guid id, CancellationToken ct = default)
    {
        var quote = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Orçamento não encontrado.");

        return pdfService.Generate(quote);
    }
}
