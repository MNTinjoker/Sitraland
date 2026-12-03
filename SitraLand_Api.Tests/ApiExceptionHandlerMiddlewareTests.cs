using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using SitraLand_Api.Middleware;

namespace SitraLand_Api.Tests;

public class ApiExceptionHandlerMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_UnhandledApiException_ReturnsGenericResponseWithoutExceptionDetails()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/products";
        context.TraceIdentifier = "trace-test-123";
        context.Response.Body = new MemoryStream();

        var middleware = new ApiExceptionHandlerMiddleware(
            _ => throw new InvalidOperationException("Sensitive database connection details"),
            NullLogger<ApiExceptionHandlerMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(context.Response.Body);
        var root = document.RootElement;

        Assert.Equal("خطای داخلی سرور رخ داد.", root.GetProperty("message").GetString());
        Assert.Equal("trace-test-123", root.GetProperty("traceId").GetString());
        Assert.DoesNotContain("Sensitive database connection details", root.ToString());
    }

    [Fact]
    public async Task InvokeAsync_NonApiException_RethrowsException()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/some-page";
        var middleware = new ApiExceptionHandlerMiddleware(
            _ => throw new InvalidOperationException("Page rendering failed"),
            NullLogger<ApiExceptionHandlerMiddleware>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(context));
    }
}
