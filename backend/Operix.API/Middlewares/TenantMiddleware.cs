using System.Security.Claims;
using Operix.Application.Interfaces;

namespace Operix.API.Middlewares;

public class TenantMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ICompanyContext companyContext)
    {
        await next(context);
    }
}

public class HttpCompanyContext(IHttpContextAccessor accessor) : ICompanyContext
{
    public Guid CompanyId
    {
        get
        {
            var header = accessor.HttpContext?.Request.Headers["X-Company-Id"].FirstOrDefault();
            return Guid.TryParse(header, out var id) ? id : Guid.Empty;
        }
    }

    public Guid UserId
    {
        get
        {
            var claim = accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
        }
    }
}
