using Operix.Application.DTOs.Clients;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Clients;

public class LookupAddressUseCase(IViaCepService viaCep)
{
    public async Task<AddressLookupResponse> ExecuteAsync(string zipCode, CancellationToken ct = default)
    {
        var result = await viaCep.LookupAsync(zipCode, ct)
            ?? throw new NotFoundException("CEP não encontrado.");

        return result;
    }
}
