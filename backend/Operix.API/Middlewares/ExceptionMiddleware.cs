using System.Text.Json;
using Operix.Domain.Exceptions;

namespace Operix.API.Middlewares;

public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IWebHostEnvironment env)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception");
            await HandleExceptionAsync(context, ex, env.IsDevelopment());
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception, bool isDev)
    {
        var (statusCode, message) = exception switch
        {
            NotFoundException e => (StatusCodes.Status404NotFound, e.Message),
            ForbiddenException e => (StatusCodes.Status403Forbidden, e.Message),
            BusinessException e => (StatusCodes.Status422UnprocessableEntity, e.Message),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno do servidor")
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        var detail = isDev && statusCode == 500
            ? $"{exception.GetType().Name}: {exception.Message}{(exception.InnerException != null ? " | " + exception.InnerException.Message : "")}"
            : null;

        var response = JsonSerializer.Serialize(new
        {
            success = false,
            message,
            detail,
            errors = Array.Empty<string>()
        });

        return context.Response.WriteAsync(response);
    }
}
