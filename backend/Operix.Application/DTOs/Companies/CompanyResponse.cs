using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Companies;

public record UserCompanyResponse(CompanyResponse Company, string Role);

public record CompanyResponse(
    Guid Id,
    string Name,
    string? TradeName,
    string? Document,
    string Segment,
    string Phone,
    string? Email,
    string? LogoUrl,
    AddressDto? Address,
    BusinessType BusinessType,
    DateTime CreatedAt
);

public record AddressDto(
    string? ZipCode,
    string? Street,
    string? Number,
    string? Complement,
    string? Neighborhood,
    string? City,
    string? State
);
