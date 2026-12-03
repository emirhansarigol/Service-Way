using System.Net;
using System.Text.Json;

namespace RepairSystem.Middlewares;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Beklenmeyen bir sistem hatası yakalandı! Method: {HttpMethod}, Path: {RequestPath}, Query: {QueryString}",
                context.Request.Method,
                context.Request.Path.Value,
                context.Request.QueryString.Value);

            if (context.Response.HasStarted)
            {
                throw;
            }

            // İstek bir API veya AJAX (fetch/axios) isteğiyse JSON hata dön
            var isApiRequest = context.Request.Path.StartsWithSegments("/api") ||
                               context.Request.Headers["X-Requested-With"] == "XMLHttpRequest";

            if (isApiRequest)
            {
                context.Response.Clear();
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                context.Response.ContentType = "application/json";

                var errorResponse = new
                {
                    StatusCode = 500,
                    Message = "Sunucu tarafında beklenmeyen bir hata oluştu.",
                    TraceId = context.TraceIdentifier
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(errorResponse));
            }
            else
            {
                // Normal tarayıcı (MVC) isteğiyse kullanıcıyı temiz hata sayfasına yönlendir
                context.Response.Clear();
                context.Response.Redirect("/Home/Error");
            }
        }
    }
}