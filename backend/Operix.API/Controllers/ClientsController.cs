using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.API.Common;
using Operix.API.Security;
using Operix.Application.Common;
using Operix.Application.DTOs.Clients;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Clients;
using Operix.Domain.Enums;

namespace Operix.API.Controllers;

// Technicians only read the name and phone of clients in their own service orders; they cannot change clients.
[ApiController]
[Route("api/clients")]
[Authorize]
[CompanyAccess]
public class ClientsController(
    ICompanyContext companyContext,
    GetClientsUseCase getClients,
    CreateClientUseCase createClient,
    GetClientUseCase getClient,
    UpdateClientUseCase updateClient,
    DeleteClientUseCase deleteClient,
    LookupAddressUseCase lookupAddress) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var requester = CompanyRequester.From(companyContext);
        if (requester.IsTechnician)
            return Ok(ApiResponse.Ok("ok", await getClients.ExecuteForTechnicianAsync(requester, search, page, pageSize, ct)));

        var result = await getClients.ExecuteAsync(companyContext.CompanyId, search, page, pageSize, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPost]
    [CompanyAccess(CompanyRole.Owner, CompanyRole.Partner, CompanyRole.Manager)]
    public async Task<IActionResult> Create([FromBody] CreateClientRequest request, CancellationToken ct)
    {
        var result = await createClient.ExecuteAsync(companyContext.CompanyId, request, ct);
        return Created($"api/clients/{result.Id}", ApiResponse.Ok("Cliente criado com sucesso.", result));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var requester = CompanyRequester.From(companyContext);
        if (requester.IsTechnician)
            return Ok(ApiResponse.Ok("ok", await getClient.ExecuteForTechnicianAsync(requester, id, ct)));

        var result = await getClient.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPut("{id:guid}")]
    [CompanyAccess(CompanyRole.Owner, CompanyRole.Partner, CompanyRole.Manager)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateClientRequest request, CancellationToken ct)
    {
        var result = await updateClient.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Ok(ApiResponse.Ok("Cliente atualizado.", result));
    }

    [HttpDelete("{id:guid}")]
    [CompanyAccess(CompanyRole.Owner, CompanyRole.Partner, CompanyRole.Manager)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await deleteClient.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(ApiResponse.Ok("Cliente removido."));
    }

    [HttpGet("address/{zipCode}")]
    public async Task<IActionResult> LookupAddress(string zipCode, CancellationToken ct)
    {
        var result = await lookupAddress.ExecuteAsync(zipCode, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }
}
