namespace Nicotin.API.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;
    
    public RequestLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }
    
    public async Task InvokeAsync(HttpContext context)
    {
        var startTime = DateTime.UtcNow;
        
        // Логируем входящий запрос
        _logger.LogInformation("Incoming Request: {Method} {Path}", 
            context.Request.Method, context.Request.Path);
        
        await _next(context);
        
        var endTime = DateTime.UtcNow;
        var duration = endTime - startTime;
        
        // Логируем ответ
        _logger.LogInformation("Response: {Method} {Path} - {StatusCode} in {Duration}ms", 
            context.Request.Method, context.Request.Path, 
            context.Response.StatusCode, duration.TotalMilliseconds);
    }
}