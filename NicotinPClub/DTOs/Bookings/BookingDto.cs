namespace Nicotin.API.DTOs.Bookings;

public class BookingDto
{
    public int BookingId { get; set; }
    public int PcId { get; set; }
    public string ComputerName { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal TotalHours { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool CanCancel { get; set; }
}