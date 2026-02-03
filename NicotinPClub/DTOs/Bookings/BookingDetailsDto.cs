namespace Nicotin.API.DTOs.Bookings;

public class BookingDetailsDto : BookingDto
{
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserPhone { get; set; } = string.Empty;
    public decimal HourlyPrice { get; set; }
}
