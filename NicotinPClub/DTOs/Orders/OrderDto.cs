namespace Nicotin.API.DTOs.Orders;

public class OrderDto
{
    public int OrderId { get; set; }
    public int PcId { get; set; }
    public string ComputerName { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool DeliveryToSeat { get; set; }
    public DateTime? DeliveryTime { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
    public string? UserName { get; set; }
    public string? UserPhone { get; set; }
    public bool CanCancel { get; set; }
}
