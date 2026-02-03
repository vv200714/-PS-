namespace Nicotin.Client.Models;

public class Transaction
{
    public int TransactionId { get; set; }
    public string Type { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int? BookingId { get; set; }
    public int? OrderId { get; set; }
    public int? GamingSessionId { get; set; }
    public bool IsPositive { get; set; }
    
    public string AmountFormatted => $"{(IsPositive ? "+" : "-")}{Math.Abs(Amount):N0} ₽";
    public string CreatedAtFormatted => CreatedAt.ToString("dd.MM.yyyy HH:mm");
    
    public string TypeText => Type switch
    {
        "deposit" => "Пополнение",
        "payment" => "Оплата",
        "refund" => "Возврат",
        "reservation" => "Резервирование",
        "bonus" => "Бонус",
        _ => Type
    };
    
    public string AmountColor => IsPositive ? "#4CAF50" : "#F44336";
}