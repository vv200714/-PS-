namespace Nicotin.Client.Models;

public class Notification
{
    public int NotificationId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public int? RelatedId { get; set; }
    public DateTime CreatedAt { get; set; }
    
    public string CreatedAtFormatted => CreatedAt.ToString("dd.MM.yyyy HH:mm");
    
    public string TypeIcon => Type switch
    {
        "booking" => "📅",
        "promotion" => "🎁",
        "system" => "ℹ️",
        "tournament" => "🏆",
        "order" => "🍔",
        _ => "📢"
    };
}