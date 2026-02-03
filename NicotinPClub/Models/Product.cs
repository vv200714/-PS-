namespace Nicotin.Client.Models;

public class Product
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsAvailable { get; set; }
    public int PreparationTimeMin { get; set; }
    
    public string CategoryIcon => Category switch
    {
        "drinks" => "🍹",
        "food" => "🍔",
        "snacks" => "🍿",
        _ => "📦"
    };
    
    public string PriceFormatted => $"{Price:N0} ₽";
    public string PreparationTime => $"{PreparationTimeMin} мин";
    
    // Для корзины
    public int Quantity { get; set; }
    public decimal Subtotal => Price * Quantity;
    public string SubtotalFormatted => $"{Subtotal:N0} ₽";
}