using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

public class GetCashRegisterReportUseCase(ICashRegisterRepository cashRegisterRepo)
{
    public async Task<CashRegisterReportResponse> ExecuteAsync(
        Guid companyId, Guid sessionId, CancellationToken ct = default)
    {
        var session = await cashRegisterRepo.GetByIdAsync(sessionId, companyId, ct)
            ?? throw new NotFoundException("Sessão de caixa não encontrada.");

        var completedSales = session.Sales.Where(s => s.Status == SaleStatus.Completed).ToList();

        var totalSales = completedSales.Sum(s => s.TotalAmount);
        var totalByCash = completedSales
            .SelectMany(s => s.Payments)
            .Where(p => p.Method == PaymentMethod.Cash)
            .Sum(p => p.Amount);
        var totalByCard = completedSales
            .SelectMany(s => s.Payments)
            .Where(p => p.Method == PaymentMethod.CreditCard || p.Method == PaymentMethod.DebitCard)
            .Sum(p => p.Amount);
        var totalByPix = completedSales
            .SelectMany(s => s.Payments)
            .Where(p => p.Method == PaymentMethod.Pix)
            .Sum(p => p.Amount);

        var totalWithdrawals = session.Movements
            .Where(m => m.Type == CashRegisterMovementType.Withdrawal)
            .Sum(m => m.Amount);
        var totalDeposits = session.Movements
            .Where(m => m.Type == CashRegisterMovementType.Deposit)
            .Sum(m => m.Amount);

        var expectedCashBalance = session.OpeningAmount + totalByCash + totalDeposits - totalWithdrawals;

        decimal? difference = null;
        if (session.ClosingAmount.HasValue)
            difference = session.ClosingAmount.Value - expectedCashBalance;

        return new CashRegisterReportResponse
        {
            TotalSales = totalSales,
            TotalByCash = totalByCash,
            TotalByCard = totalByCard,
            TotalByPix = totalByPix,
            TotalWithdrawals = totalWithdrawals,
            TotalDeposits = totalDeposits,
            ExpectedCashBalance = expectedCashBalance,
            DeclaredClosingAmount = session.ClosingAmount,
            Difference = difference
        };
    }
}
