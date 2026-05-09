using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Financial;

public class MarkAsPaidUseCase(IFinancialEntryRepository repo)
{
    public async Task<FinancialEntryResponse> ExecuteAsync(
        Guid companyId, Guid id, MarkAsPaidRequest? request = null, CancellationToken ct = default)
    {
        var entry = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Lançamento não encontrado.");

        if (entry.Status == FinancialEntryStatus.Paid)
            throw new BusinessException("Lançamento já está marcado como pago.");

        var paidAmount = request?.PaidAmount;
        var now = DateTime.UtcNow;

        if (paidAmount is null || paidAmount >= entry.Amount)
        {
            // Full payment
            entry.Status = FinancialEntryStatus.Paid;
            entry.PaidAt = now;
            await repo.UpdateAsync(entry, ct);
        }
        else
        {
            if (paidAmount <= 0)
                throw new BusinessException("O valor pago deve ser maior que zero.");

            // Partial payment
            entry.PaidAmount = paidAmount;
            entry.Status = FinancialEntryStatus.PartiallyPaid;
            entry.PaidAt = now;

            await repo.UpdateAsync(entry, ct);

            var remainder = entry.Amount - paidAmount.Value;
            var parentId = entry.ParentEntryId ?? entry.Id;

            await repo.AddAsync(new FinancialEntry
            {
                Id = Guid.NewGuid(),
                CompanyId = entry.CompanyId,
                Type = entry.Type,
                Description = entry.Description + " (saldo)",
                ClientId = entry.ClientId,
                SupplierName = entry.SupplierName,
                Amount = remainder,
                DueDate = entry.DueDate.AddDays(30),
                Category = entry.Category,
                Notes = entry.Notes,
                Status = FinancialEntryStatus.Open,
                Origin = entry.Origin,
                ServiceOrderId = entry.ServiceOrderId,
                QuoteId = entry.QuoteId,
                ParentEntryId = parentId,
                InstallmentNumber = entry.InstallmentNumber,
                TotalInstallments = entry.TotalInstallments,
                CreatedAt = now
            }, ct);
        }

        return GetFinancialEntriesUseCase.ToResponse(entry);
    }
}
