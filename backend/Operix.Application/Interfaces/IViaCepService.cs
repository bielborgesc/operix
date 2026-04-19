using Operix.Application.DTOs.Clients;

namespace Operix.Application.Interfaces;

public interface IViaCepService
{
    Task<AddressLookupResponse?> LookupAsync(string zipCode, CancellationToken ct = default);
}
