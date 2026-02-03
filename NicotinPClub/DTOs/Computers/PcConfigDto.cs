namespace Nicotin.API.DTOs.Computers;

public class PcConfigDto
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
