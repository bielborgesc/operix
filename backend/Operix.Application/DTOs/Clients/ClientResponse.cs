using Operix.Application.DTOs.Companies;
using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Clients;

public record ClientResponse(
    Guid Id,
    string Name,
    ClientType Type,
    string? Document,
    string? Phone,
    string? Email,
    AddressDto? Address,
    string? Notes,
    DateTime CreatedAt
);

public record AddressLookupResponse(
    string ZipCode,
    string Street,
    string Neighborhood,
    string City,
    string State
);

public record PagedResponse<T>(
    List<T> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages
);
