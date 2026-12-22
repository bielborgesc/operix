namespace Operix.Application.DTOs.Financial;

public record FinancialTotalsResponse(decimal OpenAmount, decimal ReceivedAmount, decimal OverdueAmount);
