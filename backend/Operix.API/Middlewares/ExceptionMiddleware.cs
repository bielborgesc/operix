using System.Text.Json;
using Operix.API.Common;
using Operix.Application.Common;
using Operix.Domain.Exceptions;
using Operix.Infrastructure.Persistence;

namespace Operix.API.Middlewares;

public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IWebHostEnvironment env)
{
    private const string InternalErrorMessage = "Erro interno do servidor";
    private const string BodyTooLargeMessage = "O conteúdo enviado é grande demais.";
    private const string BadRequestMessage = "Requisição inválida.";
    private const string DuplicateRecordMessage = "Já existe um registro com estes dados. Atualize a página e tente novamente.";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client went away; there is nobody to answer.
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message) = exception switch
        {
            NotFoundException e => (StatusCodes.Status404NotFound, e.Message),
            ForbiddenException e => (StatusCodes.Status403Forbidden, e.Message),
            UnauthorizedException e => (StatusCodes.Status401Unauthorized, e.Message),
            ConflictException e => (StatusCodes.Status409Conflict, e.Message),
            BusinessException e => (StatusCodes.Status422UnprocessableEntity, e.Message),
            TooManyAttemptsException e => (StatusCodes.Status429TooManyRequests, e.Message),
            // Kestrel reports an oversized or malformed body this way; it is the client's fault, not a server error.
            BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge } => (StatusCodes.Status413PayloadTooLarge, BodyTooLargeMessage),
            BadHttpRequestException e => (e.StatusCode, BadRequestMessage),
            _ when DatabaseErrors.IsUniqueViolation(exception) => (StatusCodes.Status409Conflict, DuplicateRecordMessage),
            _ => (StatusCodes.Status500InternalServerError, InternalErrorMessage)
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception");

        // Technical details help while developing but would leak internals in production.
        var detail = env.IsDevelopment() && statusCode == StatusCodes.Status500InternalServerError
            ? $"{exception.GetType().Name}: {exception.Message}{(exception.InnerException is null ? "" : " | " + exception.InnerException.Message)}"
            : null;

        if (exception is TooManyAttemptsException tooMany)
            context.Response.Headers.RetryAfter = RetryAfterSeconds(tooMany.RetryAfter);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsync(JsonSerializer.Serialize(ApiResponse.Error(message, detail: detail), JsonOptions));
    }

    /// <summary>Whole seconds, rounded up so the client never retries a moment too early.</summary>
    public static string RetryAfterSeconds(TimeSpan wait) => ((int)Math.Ceiling(wait.TotalSeconds)).ToString();
}
