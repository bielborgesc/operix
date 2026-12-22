namespace Operix.Application.DTOs.Clients;

/// <summary>What a technician may see of a client: enough to get in touch, nothing more.</summary>
public record ClientContactResponse(Guid Id, string Name, string? Phone);
