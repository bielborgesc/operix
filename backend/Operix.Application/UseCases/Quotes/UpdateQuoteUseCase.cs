using Operix.Application.DTOs.Quotes;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Quotes;

public class UpdateQuoteUseCase(IQuoteRepository repo)
{
    public async Task<QuoteResponse> ExecuteAsync(
        Guid companyId, Guid id, UpdateQuoteRequest request, CancellationToken ct = default)
    {
        var quote = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Orçamento não encontrado.");

        if (quote.Status != QuoteStatus.Draft && quote.Status != QuoteStatus.Sent)
            throw new BusinessException("Orçamento só pode ser editado em status Rascunho ou Enviado.");

        if (string.IsNullOrWhiteSpace(request.Description))
            throw new BusinessException("Descrição é obrigatória.");

        var subtotal = request.Items?.Sum(i => i.Quantity * i.UnitPrice) ?? 0;
        if (request.Discount > 0)
        {
            var discountValue = request.DiscountType == DiscountType.Percentage
                ? subtotal * (request.Discount / 100)
                : request.Discount;
            if (discountValue > subtotal)
                throw new BusinessException("Desconto não pode ser maior que o subtotal dos itens.");
        }

        quote.Description = request.Description.Trim();
        quote.ClientNotes = request.ClientNotes?.Trim();
        quote.InternalNotes = request.InternalNotes?.Trim();
        quote.Discount = request.Discount;
        quote.DiscountType = request.DiscountType;
        quote.ValidUntil = request.ValidUntil;
        quote.PaymentType = request.PaymentType;
        quote.InstallmentCount = request.PaymentType == PaymentType.Installment
            ? (request.InstallmentCount is > 1 ? request.InstallmentCount : 2)
            : (int?)null;
        quote.UpdatedAt = DateTime.UtcNow;

        quote.Items.Clear();
        foreach (var i in request.Items ?? [])
            quote.Items.Add(new QuoteItem
            {
                Id = Guid.NewGuid(),
                QuoteId = quote.Id,
                Type = i.Type,
                Description = i.Description,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            });

        await repo.UpdateAsync(quote, ct);
        return GetQuotesUseCase.ToResponse(quote);
    }
}
