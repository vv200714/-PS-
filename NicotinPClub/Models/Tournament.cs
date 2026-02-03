namespace Nicotin.Client.Models;

public class Tournament
{
    public int TournamentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string GameName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int MaxParticipants { get; set; }
    public int CurrentParticipants { get; set; }
    public decimal EntryFee { get; set; }
    public decimal PrizePool { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Rules { get; set; }
    public bool IsFull { get; set; }
    public bool IsRegistered { get; set; }
    public string? ParticipantStatus { get; set; }
    public DateTime RegistrationEndDate { get; set; }
    
    public string EntryFeeFormatted => EntryFee > 0 ? $"{EntryFee:N0} ₽" : "Бесплатно";
    public string PrizePoolFormatted => $"{PrizePool:N0} ₽";
    public string StartDateFormatted => StartDate.ToString("dd.MM.yyyy HH:mm");
    public string TimeUntilStart => GetTimeUntilStart();
    
    public string StatusColor => Status switch
    {
        "upcoming" => "#2196F3",    // Blue
        "ongoing" => "#4CAF50",     // Green
        "completed" => "#9E9E9E",   // Grey
        "cancelled" => "#F44336",   // Red
        _ => "#9E9E9E"
    };
    
    public string StatusText => Status switch
    {
        "upcoming" => "Скоро",
        "ongoing" => "Идет",
        "completed" => "Завершен",
        "cancelled" => "Отменен",
        _ => Status
    };
    
    public bool CanRegister => 
        Status == "upcoming" && 
        !IsFull && 
        !IsRegistered && 
        DateTime.Now < RegistrationEndDate;
    
    private string GetTimeUntilStart()
    {
        var timeLeft = StartDate - DateTime.Now;
        
        if (timeLeft.TotalDays >= 1)
            return $"Через {timeLeft.Days} д.";
        
        if (timeLeft.TotalHours >= 1)
            return $"Через {timeLeft.Hours} ч.";
        
        if (timeLeft.TotalMinutes >= 1)
            return $"Через {timeLeft.Minutes} мин.";
        
        return "Начался";
    }
}