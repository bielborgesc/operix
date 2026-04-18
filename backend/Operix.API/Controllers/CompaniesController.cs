using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.Application.DTOs.Companies;
using Operix.Application.DTOs.Members;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Companies;
using Operix.Application.UseCases.Members;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/companies")]
[Authorize]
public class CompaniesController(
    ICompanyContext companyContext,
    GetCompaniesUseCase getCompanies,
    CreateCompanyUseCase createCompany,
    GetCompanyUseCase getCompany,
    UpdateCompanyUseCase updateCompany,
    GetMembersUseCase getMembers,
    InviteMemberUseCase inviteMember,
    AcceptInviteUseCase acceptInvite,
    UpdateMemberRoleUseCase updateMemberRole,
    RemoveMemberUseCase removeMember) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await getCompanies.ExecuteAsync(companyContext.UserId, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCompanyRequest request, CancellationToken ct)
    {
        var result = await createCompany.ExecuteAsync(companyContext.UserId, request, ct);
        return Created($"api/companies/{result.Id}", new { success = true, message = "Empresa criada com sucesso.", data = result });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await getCompany.ExecuteAsync(companyContext.UserId, id, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCompanyRequest request, CancellationToken ct)
    {
        var result = await updateCompany.ExecuteAsync(companyContext.UserId, id, request, ct);
        return Ok(new { success = true, message = "Empresa atualizada.", data = result });
    }

    [HttpGet("{id:guid}/members")]
    public async Task<IActionResult> GetMembers(Guid id, CancellationToken ct)
    {
        var result = await getMembers.ExecuteAsync(companyContext.UserId, id, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPost("{id:guid}/members/invite")]
    public async Task<IActionResult> Invite(Guid id, [FromBody] InviteMemberRequest request, CancellationToken ct)
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        await inviteMember.ExecuteAsync(companyContext.UserId, id, request, baseUrl, ct);
        return Ok(new { success = true, message = "Convite enviado com sucesso." });
    }

    [HttpPost("invites/accept")]
    [AllowAnonymous]
    public async Task<IActionResult> AcceptInvite([FromQuery] string token, CancellationToken ct)
    {
        await acceptInvite.ExecuteAsync(token, companyContext.UserId, ct);
        return Ok(new { success = true, message = "Convite aceito. Bem-vindo à empresa!" });
    }

    [HttpPut("{id:guid}/members/{memberId:guid}/role")]
    public async Task<IActionResult> UpdateRole(Guid id, Guid memberId, [FromBody] UpdateMemberRoleRequest request, CancellationToken ct)
    {
        await updateMemberRole.ExecuteAsync(companyContext.UserId, id, memberId, request.Role, ct);
        return Ok(new { success = true, message = "Papel atualizado com sucesso." });
    }

    [HttpDelete("{id:guid}/members/{memberId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid memberId, CancellationToken ct)
    {
        await removeMember.ExecuteAsync(companyContext.UserId, id, memberId, ct);
        return Ok(new { success = true, message = "Membro removido." });
    }
}
