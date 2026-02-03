using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nicotin.API.Data;
using Nicotin.API.DTOs.Bookings;
using Nicotin.API.Models;
using System.Security.Claims;

namespace Nicotin.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<BookingsController> _logger;
    
    public BookingsController(
        ApplicationDbContext context,
        ILogger<BookingsController> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<BookingDto>>>> GetMyBookings(
        [FromQuery] string? status = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var query = _context.Bookings
                .Include(b => b.Computer)
                .ThenInclude(c => c.Configuration)
                .Where(b => b.UserId == userId)
                .AsQueryable();
            
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(b => b.Status == status.ToLower());
            }
            
            if (fromDate.HasValue)
            {
                query = query.Where(b => b.StartTime >= fromDate.Value);
            }
            
            if (toDate.HasValue)
            {
                query = query.Where(b => b.StartTime <= toDate.Value);
            }
            
            var bookings = await query
                .OrderByDescending(b => b.StartTime)
                .Select(b => new BookingDto
                {
                    BookingId = b.BookingId,
                    PcId = b.PcId,
                    ComputerName = b.Computer.Name,
                    Room = b.Computer.Room,
                    SeatNumber = b.Computer.SeatNumber,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    TotalHours = b.TotalHours,
                    TotalPrice = b.TotalPrice,
                    Status = b.Status,
                    PaymentStatus = b.PaymentStatus,
                    CreatedAt = b.CreatedAt,
                    CanCancel = b.Status == "confirmed" && 
                                b.StartTime > DateTime.UtcNow.AddHours(1)
                })
                .ToListAsync();
            
            return Ok(new ApiResponse<List<BookingDto>>(
                success: true,
                message: $"Найдено {bookings.Count} бронирований",
                data: bookings
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка бронирований");
            return StatusCode(500, new ApiResponse<List<BookingDto>>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<BookingDetailsDto>>> GetBooking(int id)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var booking = await _context.Bookings
                .Include(b => b.Computer)
                .ThenInclude(c => c.Configuration)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.BookingId == id && 
                                         (b.UserId == userId || b.User.IsAdmin));
            
            if (booking == null)
            {
                return NotFound(new ApiResponse<BookingDetailsDto>(
                    success: false,
                    message: "Бронирование не найдено"
                ));
            }
            
            var details = new BookingDetailsDto
            {
                BookingId = booking.BookingId,
                PcId = booking.PcId,
                ComputerName = booking.Computer.Name,
                Room = booking.Computer.Room,
                SeatNumber = booking.Computer.SeatNumber,
                HourlyPrice = booking.Computer.Configuration.HourlyPrice,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime,
                TotalHours = booking.TotalHours,
                TotalPrice = booking.TotalPrice,
                Status = booking.Status,
                PaymentStatus = booking.PaymentStatus,
                CreatedAt = booking.CreatedAt,
                CancelledAt = booking.CancelledAt,
                CancellationReason = booking.CancellationReason,
                UserName = booking.User.FullName,
                UserPhone = booking.User.Phone,
                CanCancel = booking.Status == "confirmed" && 
                           booking.StartTime > DateTime.UtcNow.AddHours(1)
            };
            
            return Ok(new ApiResponse<BookingDetailsDto>(
                success: true,
                message: "OK",
                data: details
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении бронирования ID: {BookingId}", id);
            return StatusCode(500, new ApiResponse<BookingDetailsDto>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost]
    public async Task<ActionResult<ApiResponse<BookingDto>>> CreateBooking(CreateBookingDto createBookingDto)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _context.Users.FindAsync(userId);
            
            if (user == null)
            {
                return Unauthorized(new ApiResponse<BookingDto>(
                    success: false,
                    message: "Пользователь не найден"
                ));
            }
            
            var computer = await _context.Computers
                .Include(c => c.Configuration)
                .FirstOrDefaultAsync(c => c.PcId == createBookingDto.PcId && c.IsActive);
            
            if (computer == null)
            {
                return NotFound(new ApiResponse<BookingDto>(
                    success: false,
                    message: "Компьютер не найден"
                ));
            }
            
            // Проверка доступности компьютера
            if (computer.Status != "available")
            {
                return BadRequest(new ApiResponse<BookingDto>(
                    success: false,
                    message: $"Компьютер недоступен. Текущий статус: {computer.Status}"
                ));
            }
            
            // Проверка корректности времени
            if (createBookingDto.StartTime < DateTime.UtcNow.AddMinutes(30))
            {
                return BadRequest(new ApiResponse<BookingDto>(
                    success: false,
                    message: "Бронирование должно быть минимум за 30 минут"
                ));
            }
            
            if (createBookingDto.EndTime <= createBookingDto.StartTime)
            {
                return BadRequest(new ApiResponse<BookingDto>(
                    success: false,
                    message: "Время окончания должно быть позже времени начала"
                ));
            }
            
            var minDuration = TimeSpan.FromHours(1);
            var maxDuration = TimeSpan.FromHours(6);
            var duration = createBookingDto.EndTime - createBookingDto.StartTime;
            
            if (duration < minDuration)
            {
                return BadRequest(new ApiResponse<BookingDto>(
                    success: false,
                    message: $"Минимальная продолжительность бронирования: {minDuration.TotalHours} часа"
                ));
            }
            
            if (duration > maxDuration)
            {
                return BadRequest(new ApiResponse<BookingDto>(
                    success: false,
                    message: $"Максимальная продолжительность бронирования: {maxDuration.TotalHours} часов"
                ));
            }
            
            // Проверка наложения бронирований
            var overlappingBooking = await _context.Bookings
                .AnyAsync(b => b.PcId == createBookingDto.PcId && 
                              b.Status == "confirmed" && 
                              b.StartTime < createBookingDto.EndTime && 
                              b.EndTime > createBookingDto.StartTime);
            
            if (overlappingBooking)
            {
                return BadRequest(new ApiResponse<BookingDto>(
                    success: false,
                    message: "Выбранное время уже занято"
                ));
            }
            
            // Расчет стоимости
            var totalHours = (decimal)duration.TotalHours;
            var totalPrice = totalHours * computer.Configuration.HourlyPrice;
            
            // Проверка баланса
            if (user.Balance < totalPrice)
            {
                return BadRequest(new ApiResponse<BookingDto>(
                    success: false,
                    message: $"Недостаточно средств. Требуется: {totalPrice} руб., доступно: {user.Balance} руб."
                ));
            }
            
            // Создание бронирования
            var booking = new Booking
            {
                UserId = userId,
                PcId = createBookingDto.PcId,
                StartTime = createBookingDto.StartTime,
                EndTime = createBookingDto.EndTime,
                TotalHours = totalHours,
                TotalPrice = totalPrice,
                Status = "confirmed",
                PaymentStatus = "pending",
                CreatedAt = DateTime.UtcNow
            };
            
            await _context.Bookings.AddAsync(booking);
            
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
            
            await _context.Transactions.AddAsync(transaction);
            await _context.SaveChangesAsync();
            
            var bookingDto = new BookingDto
            {
                BookingId = booking.BookingId,
                PcId = booking.PcId,
                ComputerName = computer.Name,
                Room = computer.Room,
                SeatNumber = computer.SeatNumber,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime,
                TotalHours = booking.TotalHours,
                TotalPrice = booking.TotalPrice,
                Status = booking.Status,
                PaymentStatus = booking.PaymentStatus,
                CreatedAt = booking.CreatedAt,
                CanCancel = true
            };
            
            _logger.LogInformation("Создано бронирование ID: {BookingId} для пользователя {UserId} на компьютер {PcId}", 
                booking.BookingId, userId, createBookingDto.PcId);
            
            return Ok(new ApiResponse<BookingDto>(
                success: true,
                message: "Бронирование успешно создано",
                data: bookingDto
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании бронирования");
            return StatusCode(500, new ApiResponse<BookingDto>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost("{id}/cancel")]
    public async Task<ActionResult<ApiResponse<string>>> CancelBooking(int id, [FromBody] CancelBookingDto cancelDto)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Computer)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.UserId == userId);
            
            if (booking == null)
            {
                return NotFound(new ApiResponse<string>(
                    success: false,
                    message: "Бронирование не найдено"
                ));
            }
            
            if (booking.Status != "confirmed")
            {
                return BadRequest(new ApiResponse<string>(
                    success: false,
                    message: $"Невозможно отменить бронирование со статусом: {booking.Status}"
                ));
            }
            
            if (booking.StartTime <= DateTime.UtcNow.AddHours(1))
            {
                return BadRequest(new ApiResponse<string>(
                    success: false,
                    message: "Бронирование можно отменить только за 1 час до начала"
                ));
            }
            
            // Возвращаем средства
            booking.User.Balance += booking.TotalPrice;
            booking.Status = "cancelled";
            booking.PaymentStatus = "refunded";
            booking.CancelledAt = DateTime.UtcNow;
            booking.CancellationReason = cancelDto.Reason;
            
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
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Бронирование ID: {BookingId} отменено пользователем {UserId}", 
                id, userId);
            
            return Ok(new ApiResponse<string>(
                success: true,
                message: "Бронирование успешно отменено. Средства возвращены на баланс."
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отмене бронирования ID: {BookingId}", id);
            return StatusCode(500, new ApiResponse<string>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("available-slots/{pcId}")]
    public async Task<ActionResult<ApiResponse<List<AvailableSlotDto>>>> GetAvailableSlots(
        int pcId, 
        [FromQuery] DateTime date)
    {
        try
        {
            var computer = await _context.Computers
                .FirstOrDefaultAsync(c => c.PcId == pcId && c.IsActive);
            
            if (computer == null)
            {
                return NotFound(new ApiResponse<List<AvailableSlotDto>>(
                    success: false,
                    message: "Компьютер не найден"
                ));
            }
            
            // Определяем рабочие часы клуба (10:00 - 02:00)
            var startHour = 10;
            var endHour = 26; // 02:00 следующего дня
            
            // Получаем дату в локальном времени
            var localDate = date.Date;
            var nextDate = localDate.AddDays(1);
            
            // Получаем все подтвержденные бронирования на эту дату
            var bookings = await _context.Bookings
                .Where(b => b.PcId == pcId && 
                           b.Status == "confirmed" &&
                           b.StartTime.Date == localDate)
                .OrderBy(b => b.StartTime)
                .Select(b => new 
                {
                    b.StartTime,
                    b.EndTime
                })
                .ToListAsync();
            
            // Генерируем доступные слоты
            var availableSlots = new List<AvailableSlotDto>();
            var slotDuration = TimeSpan.FromHours(1); // Минимальный слот - 1 час
            
            // Начинаем с 10:00 текущего дня
            var currentSlotStart = new DateTime(localDate.Year, localDate.Month, localDate.Day, startHour, 0, 0);
            var dayEnd = new DateTime(nextDate.Year, nextDate.Month, nextDate.Day, 2, 0, 0);
            
            // Проверяем каждый часовой слот
            while (currentSlotStart < dayEnd)
            {
                var slotEnd = currentSlotStart.Add(slotDuration);
                
                // Если слот выходит за пределы рабочего дня, пропускаем
                if (slotEnd > dayEnd)
                    break;
                
                // Проверяем, пересекается ли слот с существующими бронированиями
                var isAvailable = !bookings.Any(b => 
                    currentSlotStart < b.EndTime && 
                    slotEnd > b.StartTime);
                
                // Также проверяем, не находится ли текущее время в прошлом
                if (isAvailable && currentSlotStart > DateTime.Now)
                {
                    availableSlots.Add(new AvailableSlotDto
                    {
                        StartTime = currentSlotStart,
                        EndTime = slotEnd,
                        DurationHours = 1,
                        IsAvailable = true
                    });
                }
                
                currentSlotStart = currentSlotStart.Add(slotDuration);
            }
            
            // Группируем соседние доступные слоты в более длинные интервалы
            var groupedSlots = new List<AvailableSlotDto>();
            if (availableSlots.Any())
            {
                var currentGroup = availableSlots[0];
                
                for (int i = 1; i < availableSlots.Count; i++)
                {
                    // Если следующий слот начинается сразу после текущего
                    if (availableSlots[i].StartTime == currentGroup.EndTime)
                    {
                        // Расширяем текущую группу
                        currentGroup.EndTime = availableSlots[i].EndTime;
                        currentGroup.DurationHours = 
                            (decimal)(currentGroup.EndTime - currentGroup.StartTime).TotalHours;
                    }
                    else
                    {
                        // Добавляем текущую группу и начинаем новую
                        groupedSlots.Add(currentGroup);
                        currentGroup = availableSlots[i];
                    }
                }
                
                // Добавляем последнюю группу
                groupedSlots.Add(currentGroup);
            }
            
            return Ok(new ApiResponse<List<AvailableSlotDto>>(
                success: true,
                message: $"Найдено {groupedSlots.Count} доступных интервалов",
                data: groupedSlots
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении доступных слотов для компьютера ID: {PcId}", pcId);
            return StatusCode(500, new ApiResponse<List<AvailableSlotDto>>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("upcoming")]
    public async Task<ActionResult<ApiResponse<List<UpcomingBookingDto>>>> GetUpcomingBookings()
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var upcomingBookings = await _context.Bookings
                .Include(b => b.Computer)
                .ThenInclude(c => c.Configuration)
                .Where(b => b.UserId == userId && 
                           b.Status == "confirmed" && 
                           b.StartTime >= DateTime.UtcNow)
                .OrderBy(b => b.StartTime)
                .Take(5) // Берем ближайшие 5 бронирований
                .Select(b => new UpcomingBookingDto
                {
                    BookingId = b.BookingId,
                    ComputerName = b.Computer.Name,
                    Room = b.Computer.Room,
                    SeatNumber = b.Computer.SeatNumber,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    HoursUntilStart = (int)(b.StartTime - DateTime.UtcNow).TotalHours,
                    CanStartNow = b.StartTime <= DateTime.UtcNow.AddMinutes(15) && 
                                  b.StartTime > DateTime.UtcNow.AddMinutes(-15)
                })
                .ToListAsync();
            
            return Ok(new ApiResponse<List<UpcomingBookingDto>>(
                success: true,
                message: "OK",
                data: upcomingBookings
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении предстоящих бронирований");
            return StatusCode(500, new ApiResponse<List<UpcomingBookingDto>>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
}

public class CancelBookingDto
{
    public string Reason { get; set; } = string.Empty;
}

public class UpcomingBookingDto
{
    public int BookingId { get; set; }
    public string ComputerName { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int HoursUntilStart { get; set; }
    public bool CanStartNow { get; set; }
}