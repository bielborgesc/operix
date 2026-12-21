using Operix.Application.Common;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

/// <param name="Created">False when the request repeated a RequestId and the existing sale was returned.</param>
public record CreateSaleResult(SaleResponse Sale, bool Created);

/// <summary>
/// Checkout: the sale, its stock exits and its paid receivable are saved in one transaction,
/// so either all of them exist or none does (RN-PDV-004/005).
/// </summary>
public class CreateSaleUseCase(
    ICashRegisterRepository cashRegisterRepo,
    ISaleRepository saleRepo,
    IProductVariantRepository variantRepo,
    IStockMovementRepository movementRepo,
    IFinancialEntryRepository financialEntryRepo,
    IClientRepository clientRepo,
    ICompanyRepository companyRepo,
    IUnitOfWork unitOfWork)
{
    public async Task<CreateSaleResult> ExecuteAsync(
        CompanyRequester requester, CreateSaleRequest request, CancellationToken ct = default)
    {
        var requestId = request.RequestId ?? Guid.Empty;
        if (requestId == Guid.Empty)
            throw new BusinessException("Identificador da venda (requestId) é obrigatório.");

        var clientName = await ResolveClientNameAsync(requester, request.ClientId, ct);
        var requestHash = SaleRequestFingerprint.Compute(request);

        var outcome = await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // The register lock makes checkouts of the company run one at a time, so the
            // repeated-request check below always sees a sale committed by a previous click.
            var openSessionId = await cashRegisterRepo.LockOpenSessionAsync(requester.CompanyId, ct);

            var existing = await saleRepo.GetByRequestIdAsync(requestId, requester.CompanyId, ct);
            if (existing is not null)
            {
                // A retry repeats the same seller and the same content; anything else is a reused id.
                if (existing.SoldByUserId != requester.UserId || existing.RequestHash != requestHash)
                    throw new ConflictException("requestId já usado com outros dados.");
                return (SaleId: existing.Id, Created: false);
            }

            EnsureSessionMatches(openSessionId, request.CashRegisterSessionId);
            var sale = await BuildSaleAsync(requester, request, requestId, openSessionId!.Value, ct);
            sale.RequestHash = requestHash;
            await SaveAsync(sale, clientName, ct);
            return (SaleId: sale.Id, Created: true);
        }, ct);

        var saved = await saleRepo.GetByIdAsync(outcome.SaleId, requester.CompanyId, ct)
            ?? throw new NotFoundException("Venda não encontrada.");
        return new CreateSaleResult(SaleMapper.ToResponse(saved), outcome.Created);
    }

    private async Task<string?> ResolveClientNameAsync(CompanyRequester requester, Guid? clientId, CancellationToken ct)
    {
        if (clientId is null)
            return null;

        // Technicians only see the clients of their own service orders (requisitos 2.2, note 2).
        if (requester.IsTechnician
            && !await clientRepo.IsClientOfAssigneeAsync(clientId.Value, requester.CompanyId, requester.UserId, ct))
            throw new NotFoundException("Cliente não encontrado.");

        var client = await clientRepo.GetByIdAsync(clientId.Value, requester.CompanyId, ct)
            ?? throw new NotFoundException("Cliente não encontrado.");
        return client.Name;
    }

    private static void EnsureSessionMatches(Guid? openSessionId, Guid? expectedSessionId)
    {
        if (openSessionId is null)
            throw new BusinessException("Não há caixa aberto. Abra o caixa antes de realizar uma venda.");
        if (expectedSessionId is not null && expectedSessionId != openSessionId)
            throw new ConflictException("O caixa desta venda foi fechado. Atualize a página e confira o caixa aberto.");
    }

    private async Task<Sale> BuildSaleAsync(
        CompanyRequester requester, CreateSaleRequest request, Guid requestId, Guid sessionId, CancellationToken ct)
    {
        var sale = Sale.Start(requester.CompanyId, sessionId, requester.UserId, request.ClientId, requestId, DateTime.UtcNow);

        foreach (var item in request.Items)
        {
            var variant = await variantRepo.GetByIdAsync(item.ProductVariantId, requester.CompanyId, ct)
                ?? throw new NotFoundException("Produto não encontrado.");
            sale.AddItem(variant, item.Quantity);
        }

        sale.ApplyDiscount(request.DiscountAmount);
        foreach (var payment in request.Payments)
            sale.AddPayment(payment.Method, payment.Amount);

        // Checked before the number is reserved, so a refused sale does not use up a number.
        sale.EnsureReadyToComplete();
        return sale;
    }

    private async Task SaveAsync(Sale sale, string? clientName, CancellationToken ct)
    {
        foreach (var item in sale.Items)
            await DecrementStockAsync(sale, item, ct);

        var now = DateTime.UtcNow;
        sale.Complete(Sale.FormatNumber(await companyRepo.NextSaleNumberAsync(sale.CompanyId, ct)), now);

        await saleRepo.AddAsync(sale, ct);
        await movementRepo.AddRangeAsync(sale.CreateStockMovements(now), ct);
        await financialEntryRepo.AddAsync(sale.CreateReceivable(clientName, now), ct);
    }

    // The conditional update fails when another sale took the stock after this one read it.
    private async Task DecrementStockAsync(Sale sale, SaleItem item, CancellationToken ct)
    {
        if (await variantRepo.TryChangeStockAsync(item.ProductVariantId, sale.CompanyId, -item.Quantity, ct))
            return;

        var available = await variantRepo.GetStockAsync(item.ProductVariantId, sale.CompanyId, ct);
        throw ProductVariant.InsufficientStock(item.DisplayName, available);
    }
}
