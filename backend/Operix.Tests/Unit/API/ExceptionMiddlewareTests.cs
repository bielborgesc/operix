using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Operix.API.Middlewares;
using Operix.Application.Common;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.API;

[TestFixture]
public class ExceptionMiddlewareTests
{
    private static IWebHostEnvironment CreateEnv(bool isDevelopment = false)
    {
        var env = new Mock<IWebHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns(isDevelopment ? "Development" : "Production");
        return env.Object;
    }

    private static async Task<(int StatusCode, JsonDocument Body)> InvokeWithException(Exception exception)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var logger = NullLogger<ExceptionMiddleware>.Instance;
        var middleware = new ExceptionMiddleware(_ => throw exception, logger, CreateEnv());

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await JsonDocument.ParseAsync(context.Response.Body);

        return (context.Response.StatusCode, body);
    }

    private static async Task<(int StatusCode, JsonDocument Body)> InvokeWithNoException()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var logger = NullLogger<ExceptionMiddleware>.Instance;
        var middleware = new ExceptionMiddleware(ctx =>
        {
            ctx.Response.StatusCode = 200;
            return Task.CompletedTask;
        }, logger, CreateEnv());

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await JsonDocument.ParseAsync(context.Response.Body);

        return (context.Response.StatusCode, body);
    }

    [Test]
    public async Task ExceptionMiddleware_NotFoundException_Returns404()
    {
        var (statusCode, _) = await InvokeWithException(new NotFoundException("not found"));

        Assert.That(statusCode, Is.EqualTo(404));
    }

    [Test]
    public async Task ExceptionMiddleware_NotFoundException_ResponseSuccessIsFalse()
    {
        var (_, body) = await InvokeWithException(new NotFoundException("not found"));

        Assert.That(body.RootElement.GetProperty("success").GetBoolean(), Is.False);
    }

    [Test]
    public async Task ExceptionMiddleware_NotFoundException_ResponseMessageMatchesExceptionMessage()
    {
        var message = "resource not found";
        var (_, body) = await InvokeWithException(new NotFoundException(message));

        Assert.That(body.RootElement.GetProperty("message").GetString(), Is.EqualTo(message));
    }

    [Test]
    public async Task ExceptionMiddleware_ForbiddenException_Returns403()
    {
        var (statusCode, _) = await InvokeWithException(new ForbiddenException("forbidden"));

        Assert.That(statusCode, Is.EqualTo(403));
    }

    [Test]
    public async Task ExceptionMiddleware_ForbiddenException_ResponseSuccessIsFalse()
    {
        var (_, body) = await InvokeWithException(new ForbiddenException("forbidden"));

        Assert.That(body.RootElement.GetProperty("success").GetBoolean(), Is.False);
    }

    [Test]
    public async Task ExceptionMiddleware_ForbiddenException_ResponseMessageMatchesExceptionMessage()
    {
        var message = "access denied";
        var (_, body) = await InvokeWithException(new ForbiddenException(message));

        Assert.That(body.RootElement.GetProperty("message").GetString(), Is.EqualTo(message));
    }

    [Test]
    public async Task ExceptionMiddleware_BusinessException_Returns422()
    {
        var (statusCode, _) = await InvokeWithException(new BusinessException("business rule violated"));

        Assert.That(statusCode, Is.EqualTo(422));
    }

    [Test]
    public async Task ExceptionMiddleware_BusinessException_ResponseSuccessIsFalse()
    {
        var (_, body) = await InvokeWithException(new BusinessException("business rule violated"));

        Assert.That(body.RootElement.GetProperty("success").GetBoolean(), Is.False);
    }

    [Test]
    public async Task ExceptionMiddleware_BusinessException_ResponseMessageMatchesExceptionMessage()
    {
        var message = "invalid operation";
        var (_, body) = await InvokeWithException(new BusinessException(message));

        Assert.That(body.RootElement.GetProperty("message").GetString(), Is.EqualTo(message));
    }

    [Test]
    public async Task ExceptionMiddleware_UnhandledException_Returns500()
    {
        var (statusCode, _) = await InvokeWithException(new InvalidOperationException("unexpected"));

        Assert.That(statusCode, Is.EqualTo(500));
    }

    [Test]
    public async Task ExceptionMiddleware_UnhandledException_ResponseSuccessIsFalse()
    {
        var (_, body) = await InvokeWithException(new Exception("unexpected"));

        Assert.That(body.RootElement.GetProperty("success").GetBoolean(), Is.False);
    }

    [Test]
    public async Task ExceptionMiddleware_UnhandledException_ResponseMessageIsGeneric()
    {
        var (_, body) = await InvokeWithException(new Exception("some internal detail"));

        Assert.That(body.RootElement.GetProperty("message").GetString(),
            Is.EqualTo("Erro interno do servidor"));
    }

    [Test]
    public async Task ExceptionMiddleware_AnyException_ResponseHasEmptyErrorsArray()
    {
        var (_, body) = await InvokeWithException(new NotFoundException("x"));

        var errors = body.RootElement.GetProperty("errors");
        Assert.That(errors.GetArrayLength(), Is.EqualTo(0));
    }

    [Test]
    public async Task ExceptionMiddleware_AnyException_ContentTypeIsJson()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var logger = NullLogger<ExceptionMiddleware>.Instance;
        var middleware = new ExceptionMiddleware(_ => throw new NotFoundException("x"), logger, CreateEnv());

        await middleware.InvokeAsync(context);

        Assert.That(context.Response.ContentType, Does.Contain("application/json"));
    }

    [Test]
    public async Task ExceptionMiddleware_UnauthorizedException_Returns401()
    {
        var (statusCode, _) = await InvokeWithException(new UnauthorizedException("expired"));

        Assert.That(statusCode, Is.EqualTo(401));
    }

    [Test]
    public async Task ExceptionMiddleware_ConflictException_Returns409()
    {
        var (statusCode, _) = await InvokeWithException(new ConflictException("changed"));

        Assert.That(statusCode, Is.EqualTo(409));
    }

    [Test]
    public async Task ExceptionMiddleware_AnyException_ResponseFollowsApiShapeWithNullData()
    {
        var (_, body) = await InvokeWithException(new BusinessException("x"));

        Assert.That(body.RootElement.GetProperty("data").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test]
    public async Task ExceptionMiddleware_UnhandledExceptionOutsideDevelopment_HidesDetail()
    {
        var (_, body) = await InvokeWithException(new Exception("connection string leaked"));

        Assert.That(body.RootElement.GetProperty("detail").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    private static async Task<HttpContext> InvokeAndKeepContext(Exception exception)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var middleware = new ExceptionMiddleware(_ => throw exception, NullLogger<ExceptionMiddleware>.Instance, CreateEnv());
        await middleware.InvokeAsync(context);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        return context;
    }

    [Test]
    public async Task ExceptionMiddleware_TooManyAttempts_Returns429WithRetryAfterInSeconds()
    {
        var context = await InvokeAndKeepContext(new TooManyAttemptsException("Aguarde", TimeSpan.FromSeconds(90.2)));

        Assert.That(context.Response.StatusCode, Is.EqualTo(429));
        Assert.That(context.Response.Headers.RetryAfter.ToString(), Is.EqualTo("91"));
    }

    [Test]
    public async Task ExceptionMiddleware_BodyTooLarge_Returns413InStandardShape()
    {
        var context = await InvokeAndKeepContext(new BadHttpRequestException("Request body too large.", 413));
        var body = await JsonDocument.ParseAsync(context.Response.Body);

        Assert.That(context.Response.StatusCode, Is.EqualTo(413));
        Assert.That(body.RootElement.GetProperty("success").GetBoolean(), Is.False);
        Assert.That(body.RootElement.GetProperty("message").GetString(), Does.Contain("grande"));
    }

    [Test]
    public async Task ExceptionMiddleware_OtherBadRequest_Returns400()
    {
        var context = await InvokeAndKeepContext(new BadHttpRequestException("Unexpected end of request content.", 400));

        Assert.That(context.Response.StatusCode, Is.EqualTo(400));
    }
}
