namespace Nicotin.API.DTOs.Computers;

public class ComputerDto
{
    public int PcId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal HourlyPrice { get; set; }
    public PcConfigDto Configuration { get; set; } = new();
    public string? CurrentUserName { get; set; }
    public bool IsAvailable { get; set; }
}
