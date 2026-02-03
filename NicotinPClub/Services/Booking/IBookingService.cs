using Nicotin.API.DTOs.Bookings;
using Nicotin.API.Models;

namespace Nicotin.API.Services.Booking;

public interface IBookingService
{
    Task<Booking> CreateBookingAsync(int userId, CreateBookingDto dto);
    Task<bool> CancelBookingAsync(int userId, int bookingId, string reason);
    Task<bool> CheckAvailabilityAsync(int pcId, DateTime startTime, DateTime endTime);
    Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int pcId, DateTime date);
    Task<decimal> CalculatePriceAsync(int pcId, DateTime startTime, DateTime endTime);
}

public class BookingService : IBookingService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<BookingService> _logger;
    
    public BookingService(
        ApplicationDbContext context,
        ILogger<BookingService> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    public async Task<Booking> CreateBookingAsync(int userId, CreateBookingDto dto)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) throw new ArgumentException("Пользователь не найден");
        
        var computer = await _context.Computers
            .Include(c => c.Configuration)
            .FirstOrDefaultAsync(c => c.PcId == dto.PcId && c.IsActive);
        if (computer == null) throw new ArgumentException("Компьютер не найден");
        
        // Проверка доступности
        if (!await CheckAvailabilityAsync(dto.PcId, dto.StartTime, dto.EndTime))
            throw new InvalidOperationException("Выбранное время уже занято");
        
        // Проверка корректности времени
        if (dto.StartTime < DateTime.UtcNow.AddMinutes(30))
            throw new ArgumentException("Бронирование должно быть минимум за 30 минут");
        
        if (dto.EndTime <= dto.StartTime)
            throw new ArgumentException("Время окончания должно быть позже времени начала");
        
        // Расчет стоимости
        var totalHours = (decimal)(dto.EndTime - dto.StartTime).TotalHours;
        var totalPrice = await CalculatePriceAsync(dto.PcId, dto.StartTime, dto.EndTime);
        
        // Проверка баланса
        if (user.Balance < totalPrice)
            throw new InvalidOperationException($"Недостаточно средств. Требуется: {totalPrice} руб.");
        
        // Создание бронирования
        var booking = new Booking
        {
            UserId = userId,
            PcId = dto.PcId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            TotalHours = totalHours,
            TotalPrice = totalPrice,
            Status = "confirmed",
            PaymentStatus = "pending",
            CreatedAt = DateTime.UtcNow
        };
        
        // Резервирование средств
        user.Balance -= totalPrice;
        
        // Создание транзакции
        var transaction = new Transaction
        {
            UserId = userId,
            Type = "reservation",
            Amount = -totalPrice,
            PaymentMethod = "balance",
            Status = "completed",
            Description = $"Резервирование средств за бронирование компьютера {computer.Name}",
            BookingId = booking.BookingId,
            CreatedAt = DateTime.UtcNow
        };
        
        await _context.Bookings.AddAsync(booking);
        await _context.Transactions.AddAsync(transaction);
        
        _logger.LogInformation("Создано бронирование ID: {BookingId} для пользователя {UserId}", 
            booking.BookingId, userId);
        
        return booking;
    }
    
    public async Task<bool> CancelBookingAsync(int userId, int bookingId, string reason)
    {
        var booking = await _context.Bookings
            .Include(b => b.User)
            .Include(b => b.Computer)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId && b.UserId == userId);
        
        if (booking == null) return false;
        
        if (booking.Status != "confirmed")
            throw new InvalidOperationException($"Невозможно отменить бронирование со статусом: {booking.Status}");
        
        if (booking.StartTime <= DateTime.UtcNow.AddHours(1))
            throw new InvalidOperationException("Бронирование можно отменить только за 1 час до начала");
        
        // Возвращаем средства
        booking.User.Balance += booking.TotalPrice;
        booking.Status = "cancelled";
        booking.PaymentStatus = "refunded";
        booking.CancelledAt = DateTime.UtcNow;
        booking.CancellationReason = reason;
        
        // Создаем транзакцию возврата
        var transaction = new Transaction
        {
            UserId = userId,
            Type = "refund",
            Amount = booking.TotalPrice,
            PaymentMethod = "balance",
            Status = "completed",
            Description = $"Возврат средств за отмененное бронирование компьютера {booking.Computer.Name}",
            BookingId = booking.BookingId,
            CreatedAt = DateTime.UtcNow
        };
        
        await _context.Transactions.AddAsync(transaction);
        
        _logger.LogInformation("Бронирование ID: {BookingId} отменено пользователем {UserId}", 
            bookingId, userId);
        
        return true;
    }
    
    public async Task<bool> CheckAvailabilityAsync(int pcId, DateTime startTime, DateTime endTime)
    {
        var overlappingBooking = await _context.Bookings
            .AnyAsync(b => b.PcId == pcId && 
                          b.Status == "confirmed" && 
                          b.StartTime < endTime && 
                          b.EndTime > startTime);
        
        return !overlappingBooking;
    }
    
    public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int pcId, DateTime date)
    {
        var computer = await _context.Computers.FindAsync(pcId);
        if (computer == null) return new List<AvailableSlotDto>();
        
        // Рабочие часы: 10:00 - 02:00 следующего дня
        var startHour = 10;
        var dayEnd = date.Date.AddDays(1).AddHours(2); // 02:00 следующего дня
        
        // Получаем занятые слоты на эту дату
        var busySlots = await _context.Bookings
            .Where(b => b.PcId == pcId && 
                       b.Status == "confirmed" &&
                       b.StartTime.Date == date.Date)
            .Select(b => new { b.StartTime, b.EndTime })
            .ToListAsync();
        
        var availableSlots = new List<AvailableSlotDto>();
        var currentSlotStart = date.Date.AddHours(startHour);
        
        while (currentSlotStart < dayEnd)
        {
            var slotEnd = currentSlotStart.AddHours(1);
            if (slotEnd > dayEnd) break;
            
            // Проверяем, не занят ли слот
            var isAvailable = !busySlots.Any(b => 
                currentSlotStart < b.EndTime && slotEnd > b.StartTime);
            
            // Также проверяем, что слот в будущем
            if (isAvailable && currentSlotStart > DateTime.UtcNow)
            {
                availableSlots.Add(new AvailableSlotDto
                {
                    StartTime = currentSlotStart,
                    EndTime = slotEnd,
                    DurationHours = 1,
                    IsAvailable = true
                });
            }
            
            currentSlotStart = slotEnd;
        }
        
        return availableSlots;
    }
    
    public async Task<decimal> CalculatePriceAsync(int pcId, DateTime startTime, DateTime endTime)
    {
        var computer = await _context.Computers
            .Include(c => c.Configuration)
            .FirstOrDefaultAsync(c => c.PcId == pcId);
        
        if (computer == null) return 0;
        
        var totalHours = (decimal)(endTime - startTime).TotalHours;
        var basePrice = totalHours * computer.Configuration.HourlyPrice;
        
        // Применяем скидку за длительное бронирование
        if (totalHours >= 4) basePrice *= 0.9m; // 10% скидка
        if (totalHours >= 6) basePrice *= 0.85m; // 15% скидка
        
        return Math.Round(basePrice, 2);
    }
}