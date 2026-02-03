namespace Nicotin.API.DTOs.Bookings;

public class AvailableSlotDto
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal DurationHours { get; set; }
    public bool IsAvailable { get; set; }
}