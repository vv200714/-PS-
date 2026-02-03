using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nicotin.API.Data;
using Nicotin.API.DTOs.Computers;
using Nicotin.API.Models;

namespace Nicotin.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ComputersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ComputersController> _logger;
    
    public ComputersController(
        ApplicationDbContext context,
        ILogger<ComputersController> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<ComputerDto>>>> GetComputers(
        [FromQuery] string? status = null,
        [FromQuery] string? room = null,
        [FromQuery] int? configId = null)
    {
        try
        {
            var query = _context.Computers
                .Include(c => c.Configuration)
                .Include(c => c.CurrentUser)
                .Where(c => c.IsActive)
                .AsQueryable();
            
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(c => c.Status == status.ToLower());
            }
            
            if (!string.IsNullOrEmpty(room))
            {
                query = query.Where(c => c.Room == room);
            }
            
            if (configId.HasValue)
            {
                query = query.Where(c => c.ConfigId == configId.Value);
            }
            
            var computers = await query
                .Select(c => new ComputerDto
                {
                    PcId = c.PcId,
                    Name = c.Name,
                    Room = c.Room,
                    SeatNumber = c.SeatNumber,
                    Status = c.Status,
                    HourlyPrice = c.Configuration.HourlyPrice,
                    Configuration = new PcConfigDto
                    {
                        ConfigId = c.Configuration.ConfigId,
                        Name = c.Configuration.Name,
                        Cpu = c.Configuration.Cpu,
                        Gpu = c.Configuration.Gpu,
                        RamGb = c.Configuration.RamGb,
                        StorageGb = c.Configuration.StorageGb,
                        MonitorSize = c.Configuration.MonitorSize,
                        Peripherals = c.Configuration.Peripherals
                    },
                    CurrentUserName = c.CurrentUser != null ? c.CurrentUser.FullName : null,
                    IsAvailable = c.Status == "available"
                })
                .ToListAsync();
            
            return Ok(new ApiResponse<List<ComputerDto>>(
                success: true,
                message: $"Найдено {computers.Count} компьютеров",
                data: computers
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка компьютеров");
            return StatusCode(500, new ApiResponse<List<ComputerDto>>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<ComputerDetailsDto>>> GetComputer(int id)
    {
        try
        {
            var computer = await _context.Computers
                .Include(c => c.Configuration)
                .Include(c => c.CurrentUser)
                .FirstOrDefaultAsync(c => c.PcId == id && c.IsActive);
            
            if (computer == null)
            {
                return NotFound(new ApiResponse<ComputerDetailsDto>(
                    success: false,
                    message: "Компьютер не найден"
                ));
            }
            
            // Получаем занятые слоты на ближайшие 24 часа
            var busySlots = await _context.Bookings
                .Where(b => b.PcId == id && 
                           b.Status == "confirmed" && 
                           b.StartTime >= DateTime.UtcNow && 
                           b.StartTime <= DateTime.UtcNow.AddHours(24))
                .Select(b => new BookingSlotDto
                {
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    UserName = b.User.FullName
                })
                .ToListAsync();
            
            // Получаем текущую активную сессию
            var activeSession = await _context.GamingSessions
                .Include(gs => gs.User)
                .FirstOrDefaultAsync(gs => 
                    gs.PcId == id && 
                    gs.Status == "active");
            
            var details = new ComputerDetailsDto
            {
                PcId = computer.PcId,
                Name = computer.Name,
                Room = computer.Room,
                SeatNumber = computer.SeatNumber,
                Status = computer.Status,
                HourlyPrice = computer.Configuration.HourlyPrice,
                IpAddress = computer.IpAddress,
                MacAddress = computer.MacAddress,
                LastMaintenanceDate = computer.LastMaintenanceDate,
                Notes = computer.Notes,
                Configuration = new PcConfigDto
                {
                    ConfigId = computer.Configuration.ConfigId,
                    Name = computer.Configuration.Name,
                    Cpu = computer.Configuration.Cpu,
                    Gpu = computer.Configuration.Gpu,
                    RamGb = computer.Configuration.RamGb,
                    StorageGb = computer.Configuration.StorageGb,
                    MonitorSize = computer.Configuration.MonitorSize,
                    Peripherals = computer.Configuration.Peripherals
                },
                CurrentUserName = computer.CurrentUser?.FullName,
                ActiveSession = activeSession != null ? new ActiveSessionDto
                {
                    SessionId = activeSession.SessionId,
                    UserName = activeSession.User.FullName,
                    StartTime = activeSession.StartTime,
                    Duration = (int)(DateTime.UtcNow - activeSession.StartTime).TotalMinutes
                } : null,
                BusySlots = busySlots,
                IsAvailable = computer.Status == "available"
            };
            
            return Ok(new ApiResponse<ComputerDetailsDto>(
                success: true,
                message: "OK",
                data: details
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении информации о компьютере ID: {ComputerId}", id);
            return StatusCode(500, new ApiResponse<ComputerDetailsDto>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("rooms")]
    public async Task<ActionResult<ApiResponse<List<string>>>> GetRooms()
    {
        try
        {
            var rooms = await _context.Computers
                .Where(c => c.IsActive)
                .Select(c => c.Room)
                .Distinct()
                .ToListAsync();
            
            return Ok(new ApiResponse<List<string>>(
                success: true,
                message: "OK",
                data: rooms
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка комнат");
            return StatusCode(500, new ApiResponse<List<string>>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("configurations")]
    public async Task<ActionResult<ApiResponse<List<PcConfigDto>>>> GetConfigurations()
    {
        try
        {
            var configs = await _context.PcConfigurations
                .Where(c => c.IsActive)
                .Select(c => new PcConfigDto
                {
                    ConfigId = c.ConfigId,
                    Name = c.Name,
                    Cpu = c.Cpu,
                    Gpu = c.Gpu,
                    RamGb = c.RamGb,
                    StorageGb = c.StorageGb,
                    MonitorSize = c.MonitorSize,
                    Peripherals = c.Peripherals,
                    HourlyPrice = c.HourlyPrice
                })
                .ToListAsync();
            
            return Ok(new ApiResponse<List<PcConfigDto>>(
                success: true,
                message: "OK",
                data: configs
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении конфигураций компьютеров");
            return StatusCode(500, new ApiResponse<List<PcConfigDto>>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost("{id}/start-session")]
    public async Task<ActionResult<ApiResponse<GamingSession>>> StartSession(int id)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _context.Users.FindAsync(userId);
            
            if (user == null)
            {
                return Unauthorized(new ApiResponse<GamingSession>(
                    success: false,
                    message: "Пользователь не найден"
                ));
            }
            
            var computer = await _context.Computers
                .Include(c => c.Configuration)
                .FirstOrDefaultAsync(c => c.PcId == id && c.IsActive);
            
            if (computer == null)
            {
                return NotFound(new ApiResponse<GamingSession>(
                    success: false,
                    message: "Компьютер не найден"
                ));
            }
            
            if (computer.Status != "available")
            {
                return BadRequest(new ApiResponse<GamingSession>(
                    success: false,
                    message: $"Компьютер занят. Текущий статус: {computer.Status}"
                ));
            }
            
            // Проверяем, есть ли у пользователя активная сессия на другом компьютере
            var activeSession = await _context.GamingSessions
                .FirstOrDefaultAsync(gs => 
                    gs.UserId == userId && 
                    gs.Status == "active");
            
            if (activeSession != null)
            {
                return BadRequest(new ApiResponse<GamingSession>(
                    success: false,
                    message: "У вас уже есть активная игровая сессия"
                ));
            }
            
            // Проверяем баланс
            if (user.Balance < computer.Configuration.HourlyPrice)
            {
                return BadRequest(new ApiResponse<GamingSession>(
                    success: false,
                    message: $"Недостаточно средств. Минимальный баланс: {computer.Configuration.HourlyPrice} руб."
                ));
            }
            
            // Создаем игровую сессию
            var session = new GamingSession
            {
                UserId = userId,
                PcId = id,
                StartTime = DateTime.UtcNow,
                Status = "active"
            };
            
            // Обновляем статус компьютера
            computer.Status = "occupied";
            computer.CurrentUserId = userId;
            
            await _context.GamingSessions.AddAsync(session);
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Пользователь {UserId} начал сессию на компьютере {PcId}", 
                userId, id);
            
            return Ok(new ApiResponse<GamingSession>(
                success: true,
                message: "Игровая сессия начата",
                data: session
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при запуске сессии на компьютере ID: {ComputerId}", id);
            return StatusCode(500, new ApiResponse<GamingSession>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost("{id}/end-session")]
    public async Task<ActionResult<ApiResponse<SessionEndResponse>>> EndSession(int id)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var session = await _context.GamingSessions
                .Include(gs => gs.Computer)
                .ThenInclude(c => c.Configuration)
                .Include(gs => gs.User)
                .FirstOrDefaultAsync(gs => 
                    gs.PcId == id && 
                    gs.UserId == userId && 
                    gs.Status == "active");
            
            if (session == null)
            {
                return NotFound(new ApiResponse<SessionEndResponse>(
                    success: false,
                    message: "Активная сессия не найдена"
                ));
            }
            
            // Рассчитываем стоимость
            var endTime = DateTime.UtcNow;
            var duration = (endTime - session.StartTime).TotalMinutes;
            var hours = Math.Ceiling(duration / 60); // Округляем до целых часов
            var cost = (decimal)hours * session.Computer.Configuration.HourlyPrice;
            
            // Проверяем баланс
            if (session.User.Balance < cost)
            {
                return BadRequest(new ApiResponse<SessionEndResponse>(
                    success: false,
                    message: "Недостаточно средств для завершения сессии"
                ));
            }
            
            // Обновляем сессию
            session.EndTime = endTime;
            session.TotalMinutes = (int)duration;
            session.TotalCost = cost;
            session.PaymentMethod = "balance";
            session.Status = "completed";
            
            // Списываем средства
            session.User.Balance -= cost;
            
            // Обновляем компьютер
            session.Computer.Status = "available";
            session.Computer.CurrentUserId = null;
            
            // Создаем транзакцию
            var transaction = new Transaction
            {
                UserId = userId,
                Type = "payment",
                Amount = -cost, // Отрицательное значение - списание
                PaymentMethod = "balance",
                Status = "completed",
                Description = $"Оплата игровой сессии на компьютере {session.Computer.Name}",
                GamingSessionId = session.SessionId,
                CreatedAt = DateTime.UtcNow
            };
            
            await _context.Transactions.AddAsync(transaction);
            await _context.SaveChangesAsync();
            
            var response = new SessionEndResponse
            {
                SessionId = session.SessionId,
                StartTime = session.StartTime,
                EndTime = endTime,
                DurationMinutes = (int)duration,
                Cost = cost,
                RemainingBalance = session.User.Balance,
                ComputerName = session.Computer.Name
            };
            
            _logger.LogInformation("Пользователь {UserId} завершил сессию на компьютере {PcId}, стоимость: {Cost} руб.", 
                userId, id, cost);
            
            return Ok(new ApiResponse<SessionEndResponse>(
                success: true,
                message: "Сессия успешно завершена",
                data: response
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при завершении сессии на компьютере ID: {ComputerId}", id);
            return StatusCode(500, new ApiResponse<SessionEndResponse>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
}

public class SessionEndResponse
{
    public int SessionId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Cost { get; set; }
    public decimal RemainingBalance { get; set; }
    public string ComputerName { get; set; } = string.Empty;
}