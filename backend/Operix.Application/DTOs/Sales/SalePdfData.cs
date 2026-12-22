namespace Operix.Application.DTOs.Sales;

public record SalePdfData(
    SaleResponse Sale,
    string CompanyName,
    string? CompanyPhone,
    string? CompanyAddress,
    string SoldByUserName,
    // Local time printed on the receipt (Brasília time; see BrazilTime).
    DateTime SoldAtLocal
);
