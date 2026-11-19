using SaaSLocalBridge.Services;

namespace SaaSLocalBridge.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, FileLogWriter log)
    {
        var start = $"{context.Request.Method} {context.Request.Path}";
        log.Write("HTTP", start);
        _logger.LogInformation("Incoming request {Method} {Path}", context.Request.Method, context.Request.Path.Value);
        await _next(context);
        var done = $"{context.Request.Method} {context.Request.Path} -> {context.Response.StatusCode}";
        log.Write("HTTP", done);
        _logger.LogInformation(
            "Completed {Method} {Path} with status {StatusCode}",
            context.Request.Method,
            context.Request.Path.Value,
            context.Response.StatusCode);
    }
}
