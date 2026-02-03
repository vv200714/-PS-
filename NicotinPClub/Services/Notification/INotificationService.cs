using Nicotin.API.DTOs.Notifications;
using Nicotin.API.Models;

namespace Nicotin.API.Services.Notification;

public interface INotificationService
{
    Task<Models.Notification> CreateNotificationAsync(CreateNotificationDto dto);
    Task<Models.Notification> CreateUserNotificationAsync(int userId, string title, string message, string type, int? relatedId = null);
    Task<bool> SendPushNotificationAsync(int userId, string title, string message);
    Task MarkAsReadAsync(int userId, int notificationId);
    Task MarkAllAsReadAsync(int userId);
    Task<int> GetUnreadCountAsync(int userId);
}

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<NotificationService> _logger;
    
    public NotificationService(
        ApplicationDbContext context,
        ILogger<NotificationService> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    public async Task<Models.Notification> CreateNotificationAsync(CreateNotificationDto dto)
    {
        if (dto.UserId.HasValue)
        {
            return await CreateUserNotificationAsync(
                dto.UserId.Value,
                dto.Title,
                dto.Message,
                dto.Type ?? "system",
                dto.RelatedId);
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
                Title = dto.Title,
                Message = dto.Message,
                Type = dto.Type ?? "system",
                IsRead = false,
                RelatedId = dto.RelatedId,
                CreatedAt = DateTime.UtcNow
            }).ToList();
            
            await _context.Notifications.AddRangeAsync(notifications);
            await _context.SaveChangesAsync();
            
            // Возвращаем первую нотификацию как пример
            return notifications.First();
        }
    }
    
    public async Task<Models.Notification> CreateUserNotificationAsync(int userId, string title, string message, string type, int? relatedId = null)
    {
        var notification = new Models.Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Type = type,
            IsRead = false,
            RelatedId = relatedId,
            CreatedAt = DateTime.UtcNow
        };
        
        await _context.Notifications.AddAsync(notification);
        await _context.SaveChangesAsync();
        
        // Также отправляем push-уведомление
        await SendPushNotificationAsync(userId, title, message);
        
        _logger.LogInformation("Создано уведомление для пользователя {UserId}: {Title}", userId, title);
        
        return notification;
    }
    
    public async Task<bool> SendPushNotificationAsync(int userId, string title, string message)
    {
        try
        {
            // В реальном приложении здесь будет интеграция с Firebase Cloud Messaging
            // или другим сервисом push-уведомлений
            _logger.LogInformation("Push уведомление отправлено пользователю {UserId}: {Title} - {Message}", 
                userId, title, message);
            
            await Task.Delay(100); // Имитация отправки
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отправке push-уведомления пользователю {UserId}", userId);
            return false;
        }
    }
    
    public async Task MarkAsReadAsync(int userId, int notificationId)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId && n.UserId == userId);
        
        if (notification != null && !notification.IsRead)
        {
            notification.IsRead = true;
            await _context.SaveChangesAsync();
            
            _logger.LogDebug("Уведомление {NotificationId} отмечено как прочитанное для пользователя {UserId}", 
                notificationId, userId);
        }
    }
    
    public async Task MarkAllAsReadAsync(int userId)
    {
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
            _logger.LogDebug("Все уведомления отмечены как прочитанные для пользователя {UserId}", userId);
        }
    }
    
    public async Task<int> GetUnreadCountAsync(int userId)
    {
        return await _context.Notifications
            .CountAsync(n => n.UserId == userId && !n.IsRead);
    }
}