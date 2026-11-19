using SaaSLocalBridge.Models;
using SaaSLocalBridge.Services;

namespace SaaSLocalBridge.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IHostEnvironment _env;

    public ExceptionHandlingMiddleware(RequestDelegate next, IHostEnvironment env)
    {
        _next = next;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context, FileLogWriter log)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            log.Write("Error", context.Request.Path.Value ?? "/", ex);
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";
            var body = new ApiError
            {
                Message = "An unexpected error occurred.",
                Detail = _env.IsDevelopment() ? ex.ToString() : null
            };
            await context.Response.WriteAsJsonAsync(body);
        }
    }
}
