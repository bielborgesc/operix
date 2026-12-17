using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Financial;

/// <summary>Totals of every entry that matches the filter, not only of the page shown on screen.</summary>
public class GetFinancialTotalsUseCase(IFinancialEntryRepository repo)
{
    public async Task<FinancialTotalsResponse> ExecuteAsync(FinancialEntryFilter filter, CancellationToken ct = default)
    {
        var totals = await repo.GetTotalsAsync(filter, ct);
        return new FinancialTotalsResponse(totals.OpenAmount, totals.ReceivedAmount, totals.OverdueAmount);
    }
}
