using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nicotin.API.Data;
using Nicotin.API.DTOs.Orders;
using Nicotin.API.Models;
using System.Security.Claims;

namespace Nicotin.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<OrdersController> _logger;
    
    public OrdersController(
        ApplicationDbContext context,
        ILogger<OrdersController> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<OrderDto>>>> GetMyOrders(
        [FromQuery] string? status = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var query = _context.Orders
                .Include(o => o.Computer)
                .Include(o => o.Items)
                .ThenInclude(i => i.Product)
                .Where(o => o.UserId == userId)
                .AsQueryable();
            
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(o => o.Status == status.ToLower());
            }
            
            if (fromDate.HasValue)
            {
                query = query.Where(o => o.CreatedAt >= fromDate.Value);
            }
            
            if (toDate.HasValue)
            {
                query = query.Where(o => o.CreatedAt <= toDate.Value);
            }
            
            var orders = await query
                .OrderByDescending(o => o.CreatedAt)
                .Select(o => new OrderDto
                {
                    OrderId = o.OrderId,
                    PcId = o.PcId,
                    ComputerName = o.Computer.Name,
                    Room = o.Computer.Room,
                    SeatNumber = o.Computer.SeatNumber,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status,
                    DeliveryToSeat = o.DeliveryToSeat,
                    DeliveryTime = o.DeliveryTime,
                    Notes = o.Notes,
                    CreatedAt = o.CreatedAt,
                    Items = o.Items.Select(i => new OrderItemDto
                    {
                        OrderItemId = i.OrderItemId,
                        ProductId = i.ProductId,
                        ProductName = i.Product.Name,
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice,
                        Subtotal = i.Subtotal,
                        SpecialInstructions = i.SpecialInstructions
                    }).ToList(),
                    CanCancel = o.Status == "pending" || o.Status == "preparing"
                })
                .ToListAsync();
            
            return Ok(new ApiResponse<List<OrderDto>>(
                success: true,
                message: $"Найдено {orders.Count} заказов",
                data: orders
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка заказов");
            return StatusCode(500, new ApiResponse<List<OrderDto>>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<OrderDto>>> GetOrder(int id)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var order = await _context.Orders
                .Include(o => o.Computer)
                .Include(o => o.Items)
                .ThenInclude(i => i.Product)
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.OrderId == id && 
                                         (o.UserId == userId || o.User.IsAdmin));
            
            if (order == null)
            {
                return NotFound(new ApiResponse<OrderDto>(
                    success: false,
                    message: "Заказ не найден"
                ));
            }
            
            var orderDto = new OrderDto
            {
                OrderId = order.OrderId,
                PcId = order.PcId,
                ComputerName = order.Computer.Name,
                Room = order.Computer.Room,
                SeatNumber = order.Computer.SeatNumber,
                TotalAmount = order.TotalAmount,
                Status = order.Status,
                DeliveryToSeat = order.DeliveryToSeat,
                DeliveryTime = order.DeliveryTime,
                Notes = order.Notes,
                CreatedAt = order.CreatedAt,
                Items = order.Items.Select(i => new OrderItemDto
                {
                    OrderItemId = i.OrderItemId,
                    ProductId = i.ProductId,
                    ProductName = i.Product.Name,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    Subtotal = i.Subtotal,
                    SpecialInstructions = i.SpecialInstructions
                }).ToList(),
                UserName = order.User.FullName,
                UserPhone = order.User.Phone,
                CanCancel = order.Status == "pending" || order.Status == "preparing"
            };
            
            return Ok(new ApiResponse<OrderDto>(
                success: true,
                message: "OK",
                data: orderDto
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении заказа ID: {OrderId}", id);
            return StatusCode(500, new ApiResponse<OrderDto>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost]
    public async Task<ActionResult<ApiResponse<OrderDto>>> CreateOrder(CreateOrderDto createOrderDto)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _context.Users.FindAsync(userId);
            
            if (user == null)
            {
                return Unauthorized(new ApiResponse<OrderDto>(
                    success: false,
                    message: "Пользователь не найден"
                ));
            }
            
            // Проверяем компьютер
            var computer = await _context.Computers
                .FirstOrDefaultAsync(c => c.PcId == createOrderDto.PcId && c.IsActive);
            
            if (computer == null)
            {
                return NotFound(new ApiResponse<OrderDto>(
                    success: false,
                    message: "Компьютер не найден"
                ));
            }
            
            // Проверяем товары
            if (createOrderDto.Items == null || !createOrderDto.Items.Any())
            {
                return BadRequest(new ApiResponse<OrderDto>(
                    success: false,
                    message: "Добавьте товары в заказ"
                ));
            }
            
            var orderItems = new List<OrderItem>();
            decimal totalAmount = 0;
            
            foreach (var itemDto in createOrderDto.Items)
            {
                var product = await _context.Products
                    .FirstOrDefaultAsync(p => p.ProductId == itemDto.ProductId && p.IsAvailable);
                
                if (product == null)
                {
                    return BadRequest(new ApiResponse<OrderDto>(
                        success: false,
                        message: $"Товар с ID {itemDto.ProductId} не найден или недоступен"
                    ));
                }
                
                if (itemDto.Quantity <= 0)
                {
                    return BadRequest(new ApiResponse<OrderDto>(
                        success: false,
                        message: $"Неверное количество для товара {product.Name}"
                    ));
                }
                
                var subtotal = product.Price * itemDto.Quantity;
                
                orderItems.Add(new OrderItem
                {
                    ProductId = product.ProductId,
                    Quantity = itemDto.Quantity,
                    UnitPrice = product.Price,
                    Subtotal = subtotal,
                    SpecialInstructions = itemDto.SpecialInstructions
                });
                
                totalAmount += subtotal;
            }
            
            // Проверяем баланс
            if (user.Balance < totalAmount)
            {
                return BadRequest(new ApiResponse<OrderDto>(
                    success: false,
                    message: $"Недостаточно средств. Требуется: {totalAmount} руб., доступно: {user.Balance} руб."
                ));
            }
            
            // Создаем заказ
            var order = new Order
            {
                UserId = userId,
                PcId = createOrderDto.PcId,
                TotalAmount = totalAmount,
                Status = "pending",
                DeliveryToSeat = createOrderDto.DeliveryToSeat,
                Notes = createOrderDto.Notes,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            
            await _context.Orders.AddAsync(order);
            
            // Списываем средства
            user.Balance -= totalAmount;
            
            // Добавляем товары в заказ
            foreach (var orderItem in orderItems)
            {
                orderItem.OrderId = order.OrderId;
                await _context.OrderItems.AddAsync(orderItem);
            }
            
            // Создаем транзакцию
            var transaction = new Transaction
            {
                UserId = userId,
                Type = "payment",
                Amount = -totalAmount,
                PaymentMethod = "balance",
                Status = "completed",
                Description = $"Оплата заказа №{order.OrderId}",
                OrderId = order.OrderId,
                CreatedAt = DateTime.UtcNow
            };
            
            await _context.Transactions.AddAsync(transaction);
            
            // Создаем уведомление для администратора
            var adminNotification = new Notification
            {
                UserId = 1, // ID администратора
                Title = "Новый заказ",
                Message = $"Поступил новый заказ №{order.OrderId} от {user.FullName}",
                Type = "order",
                RelatedId = order.OrderId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            
            await _context.Notifications.AddAsync(adminNotification);
            
            // Создаем уведомление для пользователя
            var userNotification = new Notification
            {
                UserId = userId,
                Title = "Заказ принят",
                Message = $"Ваш заказ №{order.OrderId} принят в обработку. Сумма: {totalAmount} руб.",
                Type = "order",
                RelatedId = order.OrderId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            
            await _context.Notifications.AddAsync(userNotification);
            
            await _context.SaveChangesAsync();
            
            var orderDto = new OrderDto
            {
                OrderId = order.OrderId,
                PcId = order.PcId,
                ComputerName = computer.Name,
                Room = computer.Room,
                SeatNumber = computer.SeatNumber,
                TotalAmount = order.TotalAmount,
                Status = order.Status,
                DeliveryToSeat = order.DeliveryToSeat,
                Notes = order.Notes,
                CreatedAt = order.CreatedAt,
                Items = orderItems.Select(i => new OrderItemDto
                {
                    OrderItemId = i.OrderItemId,
                    ProductId = i.ProductId,
                    ProductName = _context.Products
                        .First(p => p.ProductId == i.ProductId).Name,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    Subtotal = i.Subtotal,
                    SpecialInstructions = i.SpecialInstructions
                }).ToList(),
                CanCancel = true
            };
            
            _logger.LogInformation("Создан заказ ID: {OrderId} для пользователя {UserId} на сумму {TotalAmount}", 
                order.OrderId, userId, totalAmount);
            
            return Ok(new ApiResponse<OrderDto>(
                success: true,
                message: "Заказ успешно создан",
                data: orderDto
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании заказа");
            return StatusCode(500, new ApiResponse<OrderDto>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost("{id}/cancel")]
    public async Task<ActionResult<ApiResponse<string>>> CancelOrder(int id)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == userId);
            
            if (order == null)
            {
                return NotFound(new ApiResponse<string>(
                    success: false,
                    message: "Заказ не найден"
                ));
            }
            
            if (order.Status != "pending" && order.Status != "preparing")
            {
                return BadRequest(new ApiResponse<string>(
                    success: false,
                    message: $"Невозможно отменить заказ со статусом: {order.Status}"
                ));
            }
            
            // Возвращаем средства
            order.User.Balance += order.TotalAmount;
            order.Status = "cancelled";
            order.UpdatedAt = DateTime.UtcNow;
            
            // Создаем транзакцию возврата
            var transaction = new Transaction
            {
                UserId = userId,
                Type = "refund",
                Amount = order.TotalAmount,
                PaymentMethod = "balance",
                Status = "completed",
                Description = $"Возврат средств за отмененный заказ №{order.OrderId}",
                OrderId = order.OrderId,
                CreatedAt = DateTime.UtcNow
            };
            
            await _context.Transactions.AddAsync(transaction);
            
            // Создаем уведомление для администратора
            var adminNotification = new Notification
            {
                UserId = 1, // ID администратора
                Title = "Заказ отменен",
                Message = $"Заказ №{order.OrderId} отменен пользователем {order.User.FullName}",
                Type = "order",
                RelatedId = order.OrderId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            
            await _context.Notifications.AddAsync(adminNotification);
            
            // Создаем уведомление для пользователя
            var userNotification = new Notification
            {
                UserId = userId,
                Title = "Заказ отменен",
                Message = $"Ваш заказ №{order.OrderId} успешно отменен. Средства возвращены на баланс.",
                Type = "order",
                RelatedId = order.OrderId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            
            await _context.Notifications.AddAsync(userNotification);
            
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Заказ ID: {OrderId} отменен пользователем {UserId}", 
                id, userId);
            
            return Ok(new ApiResponse<string>(
                success: true,
                message: "Заказ успешно отменен. Средства возвращены на баланс."
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отмене заказа ID: {OrderId}", id);
            return StatusCode(500, new ApiResponse<string>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
}