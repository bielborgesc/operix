using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

public class OpenCashRegisterUseCase(ICashRegisterRepository cashRegisterRepo)
{
    public async Task<CashRegisterSessionResponse> ExecuteAsync(
        Guid companyId, Guid userId, OpenCashRegisterRequest request, CancellationToken ct = default)
    {
        var existing = await cashRegisterRepo.GetOpenSessionAsync(companyId, ct);
        if (existing != null)
            throw new BusinessException("Já existe um caixa aberto para esta empresa.");

        var session = new CashRegisterSession
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            OpenedByUserId = userId,
            OpeningAmount = request.OpeningAmount,
            Status = CashRegisterStatus.Open,
            OpenedAt = DateTime.UtcNow
        };

        var openingMovement = new CashRegisterMovement
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            CreatedByUserId = userId,
            Type = CashRegisterMovementType.Opening,
            Amount = request.OpeningAmount,
            Notes = "Abertura de caixa",
            CreatedAt = DateTime.UtcNow
        };

        await cashRegisterRepo.AddSessionAsync(session, ct);
        await cashRegisterRepo.AddMovementAsync(openingMovement, ct);

        return MapToResponse(session, [openingMovement]);
    }

    private static CashRegisterSessionResponse MapToResponse(
        CashRegisterSession session, List<CashRegisterMovement> movements) => new()
    {
        Id = session.Id,
        CompanyId = session.CompanyId,
        OpenedByUserId = session.OpenedByUserId,
        ClosedByUserId = session.ClosedByUserId,
        OpeningAmount = session.OpeningAmount,
        ClosingAmount = session.ClosingAmount,
        Status = session.Status.ToString(),
        OpenedAt = session.OpenedAt,
        ClosedAt = session.ClosedAt,
        Movements = movements.Select(m => new CashRegisterMovementResponse
        {
            Id = m.Id,
            Type = m.Type.ToString(),
            Amount = m.Amount,
            Notes = m.Notes,
            CreatedAt = m.CreatedAt
        }).ToList(),
        TotalSales = 0,
        SaleCount = 0
    };
}
