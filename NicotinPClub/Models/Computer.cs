namespace Nicotin.Client.Models;

public class Computer
{
    public int PcId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal HourlyPrice { get; set; }
    public PcConfiguration Configuration { get; set; } = new();
    public string? CurrentUserName { get; set; }
    public bool IsAvailable { get; set; }
    
    public string StatusColor => Status switch
    {
        "available" => "#4CAF50", // Green
        "occupied" => "#F44336",   // Red
        "reserved" => "#FF9800",   // Orange
        "maintenance" => "#9E9E9E", // Grey
        _ => "#9E9E9E"
    };
    
    public string StatusText => Status switch
    {
        "available" => "Свободен",
        "occupied" => "Занят",
        "reserved" => "Забронирован",
        "maintenance" => "Тех. работы",
        _ => Status
    };
    
    public string HourlyPriceFormatted => $"{HourlyPrice:N0} ₽/час";
    
    public string ShortDescription => 
        $"{Configuration.Cpu}, {Configuration.Gpu}, {Configuration.RamGb}GB RAM";
}

public class PcConfiguration
{
    public int ConfigId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Cpu { get; set; } = string.Empty;
    public string Gpu { get; set; } = string.Empty;
    public int RamGb { get; set; }
    public int StorageGb { get; set; }
    public string MonitorSize { get; set; } = string.Empty;
    public string Peripherals { get; set; } = string.Empty;
    public decimal HourlyPrice { get; set; }
}