namespace Nicotin.Client.Models;

public class Order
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
    public List<OrderItem> Items { get; set; } = new();
    public bool CanCancel { get; set; }
    
    public string TotalAmountFormatted => $"{TotalAmount:N0} ₽";
    public string CreatedAtFormatted => CreatedAt.ToString("dd.MM.yyyy HH:mm");
    
    public string StatusColor => Status switch
    {
        "pending" => "#FF9800",      // Orange
        "preparing" => "#2196F3",    // Blue
        "ready" => "#4CAF50",        // Green
        "delivered" => "#9C27B0",    // Purple
        "cancelled" => "#F44336",    // Red
        _ => "#9E9E9E"
    };
    
    public string StatusText => Status switch
    {
        "pending" => "Ожидает",
        "preparing" => "Готовится",
        "ready" => "Готов",
        "delivered" => "Доставлен",
        "cancelled" => "Отменен",
        _ => Status
    };
    
    public int TotalItems => Items.Sum(i => i.Quantity);
}

public class OrderItem
{
    public int OrderItemId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal { get; set; }
    public string? SpecialInstructions { get; set; }
    
    public string SubtotalFormatted => $"{Subtotal:N0} ₽";
}