using Operix.Application.DTOs.Clients;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Domain.ValueObjects;

namespace Operix.Application.UseCases.Clients;

public class UpdateClientUseCase(IClientRepository clientRepo)
{
    public async Task<ClientResponse> ExecuteAsync(Guid companyId, Guid clientId, UpdateClientRequest request, CancellationToken ct = default)
    {
        var client = await clientRepo.GetByIdAsync(clientId, companyId, ct)
            ?? throw new NotFoundException("Cliente não encontrado.");

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new BusinessException("Nome é obrigatório.");
        if (string.IsNullOrWhiteSpace(request.Phone))
            throw new BusinessException("Telefone é obrigatório.");

        if (!string.IsNullOrWhiteSpace(request.Document))
        {
            if (request.Type == ClientType.Individual && !DocumentValidator.IsValidCpf(request.Document))
                throw new BusinessException("CPF inválido.");
            if (request.Type == ClientType.Company && !DocumentValidator.IsValidCnpj(request.Document))
                throw new BusinessException("CNPJ inválido.");
        }

        client.Name = request.Name.Trim();
        client.Type = request.Type;
        client.Document = string.IsNullOrWhiteSpace(request.Document) ? null : request.Document.Trim();
        client.Phone = request.Phone.Trim();
        client.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        client.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        client.Address = new Address
        {
            ZipCode = request.ZipCode,
            Street = request.Street,
            Number = request.Number,
            Complement = request.Complement,
            Neighborhood = request.Neighborhood,
            City = request.City,
            State = request.State
        };

        await clientRepo.UpdateAsync(client, ct);
        return GetClientsUseCase.ToResponse(client);
    }
}
