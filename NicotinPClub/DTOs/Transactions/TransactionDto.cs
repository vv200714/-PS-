namespace Nicotin.API.DTOs.Transactions;

public class TransactionDto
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
}

public class TransactionSummaryDto
{
    public decimal CurrentBalance { get; set; }
    public decimal TotalDeposits { get; set; }
    public decimal TotalSpent { get; set; }
    public decimal DepositsThisMonth { get; set; }
    public decimal SpentThisMonth { get; set; }
    public TransactionDto? LastTransaction { get; set; }
}