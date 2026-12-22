using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.API.Common;
using Operix.API.Security;
using Operix.Application.Common;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.ServiceOrders;
using Operix.Domain.Enums;

namespace Operix.API.Controllers;

// Every member can work on service orders; technicians only see the ones assigned to them.
[ApiController]
[Route("api/service-orders")]
[Authorize]
[CompanyAccess]
public class ServiceOrdersController(
    ICompanyContext companyContext,
    GetServiceOrdersUseCase getOrders,
    CreateServiceOrderUseCase createOrder,
    GetServiceOrderUseCase getOrder,
    UpdateServiceOrderUseCase updateOrder,
    DeleteServiceOrderUseCase deleteOrder,
    ChangeServiceOrderStatusUseCase changeStatus) : ControllerBase
{
    private CompanyRequester Requester => CompanyRequester.From(companyContext);

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] ServiceOrderStatus? status,
        [FromQuery] Guid? clientId,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await getOrders.ExecuteAsync(Requester, search, status, clientId, startDate, endDate, page, pageSize, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateServiceOrderRequest request, CancellationToken ct)
    {
        var result = await createOrder.ExecuteAsync(Requester, request, ct);
        return Created($"api/service-orders/{result.Id}", ApiResponse.Ok("OS criada com sucesso.", result));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await getOrder.ExecuteAsync(Requester, id, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateServiceOrderRequest request, CancellationToken ct)
    {
        var result = await updateOrder.ExecuteAsync(Requester, id, request, ct);
        return Ok(ApiResponse.Ok("OS atualizada.", result));
    }

    [HttpDelete("{id:guid}")]
    [CompanyAccess(CompanyRole.Owner, CompanyRole.Partner)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await deleteOrder.ExecuteAsync(Requester, id, ct);
        return Ok(ApiResponse.Ok("OS removida."));
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] ChangeStatusRequest request, CancellationToken ct)
    {
        var result = await changeStatus.ExecuteAsync(Requester, id, request, ct);
        return Ok(ApiResponse.Ok("Status atualizado.", result));
    }
}
