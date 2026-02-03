using System.ComponentModel.DataAnnotations;

namespace Nicotin.API.DTOs.Orders;

public class CreateOrderDto
{
    [Required(ErrorMessage = "Выберите компьютер")]
    public int PcId { get; set; }
    
    public bool DeliveryToSeat { get; set; } = true;
    public string? Notes { get; set; }
    
    [Required(ErrorMessage = "Добавьте товары в заказ")]
    [MinLength(1, ErrorMessage = "Заказ должен содержать минимум 1 товар")]
    public List<OrderItemDto> Items { get; set; } = new();
}

public class OrderItemDto
{
    [Required(ErrorMessage = "Выберите товар")]
    public int ProductId { get; set; }
    
    [Required(ErrorMessage = "Укажите количество")]
    [Range(1, 100, ErrorMessage = "Количество должно быть от 1 до 100")]
    public int Quantity { get; set; }
    
    public string? SpecialInstructions { get; set; }
}