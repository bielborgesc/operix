using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Companies;

public record UpdateCompanyRequest(
    string Name,
    string? TradeName,
    string? Document,
    string Segment,
    string Phone,
    string? Email,
    string? LogoUrl,
    BusinessType? BusinessType,
    string? ZipCode,
    string? Street,
    string? Number,
    string? Complement,
    string? Neighborhood,
    string? City,
    string? State
);
