using System.Net;

namespace SaaSLocalBridge.Middleware;

public class LocalhostOnlyMiddleware
{
    private readonly RequestDelegate _next;

    public LocalhostOnlyMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var remote = context.Connection.RemoteIpAddress;
        if (remote != null && remote.IsIPv4MappedToIPv6)
        {
            remote = remote.MapToIPv4();
        }

        if (remote is not null && !IPAddress.IsLoopback(remote))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { message = "Only loopback (localhost) connections are allowed." });
            return;
        }

        await _next(context);
    }
}
