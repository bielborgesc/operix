using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Operix.API.Common;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.API.Security;

/// <summary>
/// Requires the caller to be an active member of the company the request targets, optionally
/// with one of the given roles. The company comes from the X-Company-Id header, or from a route
/// value when <see cref="RouteKey"/> is set. Every company-scoped controller must carry it:
/// use cases trust the company id resolved here.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class CompanyAccessAttribute(params CompanyRole[] allowedRoles) : Attribute, IAsyncAuthorizationFilter
{
    public const string CompanyHeader = "X-Company-Id";
    internal const string MembershipItemKey = "Operix.CompanyMembership";

    /// <summary>Name of the route value holding the company id, for routes like /companies/{id}/...</summary>
    public string? RouteKey { get; set; }

    // An authorization filter runs before model binding and validation, so a caller without access
    // gets 403 instead of learning how the request body is validated.
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;

        // Checked first: without a session the answer is always 401, whatever the headers say.
        if (!Guid.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            context.Result = new UnauthorizedObjectResult(ApiResponse.Error("Sessão inválida."));
            return;
        }

        if (!TryReadCompanyId(context, out var companyId))
        {
            context.Result = new BadRequestObjectResult(ApiResponse.Error("Empresa não informada ou inválida."));
            return;
        }

        var membership = await ResolveMembershipAsync(http, userId, companyId);
        if (membership is null || !membership.IsActive)
        {
            context.Result = Forbidden("Você não tem acesso a esta empresa.");
            return;
        }

        if (allowedRoles.Length > 0 && !allowedRoles.Contains(membership.Role))
            context.Result = Forbidden("Seu papel na empresa não permite esta ação.");
    }

    private bool TryReadCompanyId(AuthorizationFilterContext context, out Guid companyId)
    {
        var raw = RouteKey is null
            ? context.HttpContext.Request.Headers[CompanyHeader].FirstOrDefault()
            : context.RouteData.Values[RouteKey]?.ToString();
        return Guid.TryParse(raw, out companyId) && companyId != Guid.Empty;
    }

    // Class and action attributes both run; the membership is loaded once per request.
    private static async Task<CompanyMember?> ResolveMembershipAsync(HttpContext http, Guid userId, Guid companyId)
    {
        if (http.Items[MembershipItemKey] is CompanyMember cached && cached.CompanyId == companyId)
            return cached;

        var memberRepo = http.RequestServices.GetRequiredService<ICompanyMemberRepository>();
        var membership = await memberRepo.GetByUserAndCompanyAsync(userId, companyId, http.RequestAborted);
        if (membership is { IsActive: true })
            http.Items[MembershipItemKey] = membership;
        return membership;
    }

    private static ObjectResult Forbidden(string message) =>
        new(ApiResponse.Error(message)) { StatusCode = StatusCodes.Status403Forbidden };
}
