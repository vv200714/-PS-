using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nicotin.API.Data;
using Nicotin.API.DTOs.Notifications;
using System.Security.Claims;

namespace Nicotin.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<NotificationsController> _logger;
    
    public NotificationsController(
        ApplicationDbContext context,
        ILogger<NotificationsController> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<NotificationDto>>>> GetNotifications(
        [FromQuery] bool? unreadOnly = false,
        [FromQuery] string? type = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var query = _context.Notifications
                .Where(n => n.UserId == userId)
                .AsQueryable();
            
            if (unreadOnly == true)
            {
                query = query.Where(n => !n.IsRead);
            }
            
            if (!string.IsNullOrEmpty(type))
            {
                query = query.Where(n => n.Type == type);
            }
            
            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            
            var notifications = await query
                .OrderByDescending(n => n.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(n => new NotificationDto
                {
                    NotificationId = n.NotificationId,
                    Title = n.Title,
                    Message = n.Message,
                    Type = n.Type,
                    IsRead = n.IsRead,
                    RelatedId = n.RelatedId,
                    CreatedAt = n.CreatedAt
                })
                .ToListAsync();
            
            var response = new NotificationListResponse
            {
                Notifications = notifications,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages,
                UnreadCount = await _context.Notifications
                    .Where(n => n.UserId == userId && !n.IsRead)
                    .CountAsync()
            };
            
            return Ok(new ApiResponse<NotificationListResponse>(
                success: true,
                message = $"Найдено {totalCount} уведомлений",
                data: response
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении уведомлений");
            return StatusCode(500, new ApiResponse<NotificationListResponse>(
                success: false,
                message = "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost("{id}/read")]
    public async Task<ActionResult<ApiResponse<string>>> MarkAsRead(int id)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.NotificationId == id && n.UserId == userId);
            
            if (notification == null)
            {
                return NotFound(new ApiResponse<string>(
                    success: false,
                    message = "Уведомление не найдено"
                ));
            }
            
            if (!notification.IsRead)
            {
                notification.IsRead = true;
                await _context.SaveChangesAsync();
                
                _logger.LogInformation("Пользователь {UserId} прочитал уведомление {NotificationId}", 
                    userId, id);
            }
            
            return Ok(new ApiResponse<string>(
                success: true,
                message = "Уведомление отмечено как прочитанное"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отметке уведомления как прочитанного ID: {NotificationId}", id);
            return StatusCode(500, new ApiResponse<string>(
                success: false,
                message = "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost("read-all")]
    public async Task<ActionResult<ApiResponse<string>>> MarkAllAsRead()
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var unreadNotifications = await _context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();
            
            foreach (var notification in unreadNotifications)
            {
                notification.IsRead = true;
            }
            
            if (unreadNotifications.Any())
            {
                await _context.SaveChangesAsync();
                
                _logger.LogInformation("Пользователь {UserId} отметил все уведомления как прочитанные", userId);
            }
            
            return Ok(new ApiResponse<string>(
                success: true,
                message = "Все уведомления отмечены как прочитанные"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отметке всех уведомлений как прочитанных");
            return StatusCode(500, new ApiResponse<string>(
                success: false,
                message = "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse<string>>> DeleteNotification(int id)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.NotificationId == id && n.UserId == userId);
            
            if (notification == null)
            {
                return NotFound(new ApiResponse<string>(
                    success: false,
                    message = "Уведомление не найдено"
                ));
            }
            
            _context.Notifications.Remove(notification);
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Пользователь {UserId} удалил уведомление {NotificationId}", 
                userId, id);
            
            return Ok(new ApiResponse<string>(
                success: true,
                message = "Уведомление удалено"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении уведомления ID: {NotificationId}", id);
            return StatusCode(500, new ApiResponse<string>(
                success: false,
                message = "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost]
    public async Task<ActionResult<ApiResponse<NotificationDto>>> CreateNotification([FromBody] CreateNotificationDto createDto)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            // Проверяем, является ли пользователь администратором
            var user = await _context.Users.FindAsync(userId);
            if (user == null || !user.IsAdmin)
            {
                return Forbid();
            }
            
            if (createDto.UserId.HasValue)
            {
                // Отправляем уведомление конкретному пользователю
                var notification = new Models.Notification
                {
                    UserId = createDto.UserId.Value,
                    Title = createDto.Title,
                    Message = createDto.Message,
                    Type = createDto.Type ?? "system",
                    IsRead = false,
                    RelatedId = createDto.RelatedId,
                    CreatedAt = DateTime.UtcNow
                };
                
                await _context.Notifications.AddAsync(notification);
            }
            else
            {
                // Отправляем всем пользователям
                var allUsers = await _context.Users
                    .Where(u => u.IsActive)
                    .Select(u => u.UserId)
                    .ToListAsync();
                
                var notifications = allUsers.Select(userId => new Models.Notification
                {
                    UserId = userId,
                    Title = createDto.Title,
                    Message = createDto.Message,
                    Type = createDto.Type ?? "system",
                    IsRead = false,
                    RelatedId = createDto.RelatedId,
                    CreatedAt = DateTime.UtcNow
                });
                
                await _context.Notifications.AddRangeAsync(notifications);
            }
            
            await _context.SaveChangesAsync();
            
            var notificationDto = new NotificationDto
            {
                Title = createDto.Title,
                Message = createDto.Message,
                Type = createDto.Type ?? "system",
                IsRead = false,
                RelatedId = createDto.RelatedId,
                CreatedAt = DateTime.UtcNow
            };
            
            _logger.LogInformation("Создано новое уведомление: {Title}", createDto.Title);
            
            return Ok(new ApiResponse<NotificationDto>(
                success: true,
                message = "Уведомление отправлено",
                data = notificationDto
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании уведомления");
            return StatusCode(500, new ApiResponse<NotificationDto>(
                success: false,
                message = "Внутренняя ошибка сервера"
            ));
        }
    }
}

public class NotificationDto
{
    public int NotificationId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public int? RelatedId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class NotificationListResponse
{
    public List<NotificationDto> Notifications { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public int UnreadCount { get; set; }
}

public class CreateNotificationDto
{
    public int? UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Type { get; set; }
    public int? RelatedId { get; set; }
}