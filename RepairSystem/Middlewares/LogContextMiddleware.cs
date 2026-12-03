using Serilog.Context;

namespace RepairSystem.Middlewares;

public class LogContextMiddleware
{
    private readonly RequestDelegate _next;

    public LogContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var userName = context.User.Identity?.IsAuthenticated == true
            ? context.User.Identity.Name ?? "UnknownUser"
            : "Anonymous";

        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "UnknownIp";

        using (LogContext.PushProperty("UserName", userName))
        using (LogContext.PushProperty("ClientIp", clientIp))
        {
            await _next(context);
        }
    }
}