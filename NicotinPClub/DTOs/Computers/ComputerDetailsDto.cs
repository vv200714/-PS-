namespace Nicotin.API.DTOs.Computers;

public class ComputerDetailsDto : ComputerDto
{
    public string? IpAddress { get; set; }
    public string? MacAddress { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public string? Notes { get; set; }
    public ActiveSessionDto? ActiveSession { get; set; }
    public List<BookingSlotDto> BusySlots { get; set; } = new();
}

public class ActiveSessionDto
{
    public int SessionId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public int Duration { get; set; }
}

public class BookingSlotDto
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string? UserName { get; set; }
}
