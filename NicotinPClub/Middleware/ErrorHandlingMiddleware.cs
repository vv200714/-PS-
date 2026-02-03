using System.Net;
using System.Text.Json;

namespace Nicotin.API.Middleware;

public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;
    
    public ErrorHandlingMiddleware(
        RequestDelegate next,
        ILogger<ErrorHandlingMiddleware> logger)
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
            await HandleExceptionAsync(context, ex);
        }
    }
    
    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        _logger.LogError(exception, "Необработанное исключение: {Message}", exception.Message);
        
        var response = context.Response;
        response.ContentType = "application/json";
        
        var (statusCode, message) = GetStatusCodeAndMessage(exception);
        response.StatusCode = (int)statusCode;
        
        var apiResponse = new ApiResponse<object>
        {
            Success = false,
            Message = message
        };
        
        var result = JsonSerializer.Serialize(apiResponse);
        await response.WriteAsync(result);
    }
    
    private (HttpStatusCode statusCode, string message) GetStatusCodeAndMessage(Exception exception)
    {
        return exception switch
        {
            ArgumentException or InvalidOperationException => 
                (HttpStatusCode.BadRequest, exception.Message),
            UnauthorizedAccessException => 
                (HttpStatusCode.Unauthorized, "Доступ запрещен"),
            KeyNotFoundException => 
                (HttpStatusCode.NotFound, "Ресурс не найден"),
            _ => (HttpStatusCode.InternalServerError, "Внутренняя ошибка сервера")
        };
    }
}