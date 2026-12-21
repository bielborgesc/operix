using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

public class GetCashRegisterReportUseCase(ICashRegisterRepository cashRegisterRepo)
{
    public async Task<CashRegisterReportResponse> ExecuteAsync(
        Guid companyId, Guid sessionId, CancellationToken ct = default)
    {
        var session = await cashRegisterRepo.GetByIdAsync(sessionId, companyId, ct)
            ?? throw new NotFoundException("Sessão de caixa não encontrada.");

        var summary = session.Summarize();
        return new CashRegisterReportResponse
        {
            TotalSales = summary.TotalSales,
            SaleCount = summary.SaleCount,
            TotalByCash = summary.TotalByCash,
            TotalByCard = summary.TotalByCard,
            TotalByPix = summary.TotalByPix,
            TotalWithdrawals = summary.TotalWithdrawals,
            TotalDeposits = summary.TotalDeposits,
            ExpectedCashBalance = summary.ExpectedCashBalance,
            DeclaredClosingAmount = summary.DeclaredClosingAmount,
            Difference = summary.Difference
        };
    }
}
