using Microsoft.Extensions.Options;
using SaaSLocalBridge.Services;

namespace SaaSLocalBridge.Middleware;

public class ApiKeyMiddleware
{
    private readonly RequestDelegate _next;

    public ApiKeyMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, IOptions<BridgeOptions> options)
    {
        if (HttpMethods.IsOptions(context.Request.Method))
        {
            await _next(context);
            return;
        }

        var o = options.Value;
        var header = o.ApiKeyHeader;
        if (string.IsNullOrWhiteSpace(header))
            header = "X-API-Key";

        if (!context.Request.Headers.TryGetValue(header, out var provided))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { message = $"Missing API key header: {header}" });
            return;
        }

        var key = provided.ToString();
        if (!string.Equals(key, o.ApiKey, StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { message = "Invalid API key." });
            return;
        }

        await _next(context);
    }
}
