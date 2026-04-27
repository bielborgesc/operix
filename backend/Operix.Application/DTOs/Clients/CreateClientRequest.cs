using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Clients;

public record CreateClientRequest(
    string Name,
    ClientType Type,
    string? Document,
    string? Phone,
    string? Email,
    string? ZipCode,
    string? Street,
    string? Number,
    string? Complement,
    string? Neighborhood,
    string? City,
    string? State,
    string? Notes
);
