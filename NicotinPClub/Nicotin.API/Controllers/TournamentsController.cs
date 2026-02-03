using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nicotin.API.Data;
using Nicotin.API.DTOs.Tournaments;
using Nicotin.API.Models;
using System.Security.Claims;

namespace Nicotin.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TournamentsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<TournamentsController> _logger;
    
    public TournamentsController(
        ApplicationDbContext context,
        ILogger<TournamentsController> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<TournamentDto>>>> GetTournaments(
        [FromQuery] string? status = null,
        [FromQuery] string? game = null,
        [FromQuery] bool? upcomingOnly = true)
    {
        try
        {
            var query = _context.Tournaments
                .Include(t => t.Participants)
                .AsQueryable();
            
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(t => t.Status == status.ToLower());
            }
            
            if (!string.IsNullOrEmpty(game))
            {
                query = query.Where(t => t.GameName.Contains(game));
            }
            
            if (upcomingOnly == true)
            {
                query = query.Where(t => t.Status == "upcoming");
            }
            
            var tournaments = await query
                .OrderBy(t => t.StartDate)
                .Select(t => new TournamentDto
                {
                    TournamentId = t.TournamentId,
                    Name = t.Name,
                    GameName = t.GameName,
                    Description = t.Description,
                    MaxParticipants = t.MaxParticipants,
                    CurrentParticipants = t.Participants.Count,
                    EntryFee = t.EntryFee,
                    PrizePool = t.PrizePool,
                    StartDate = t.StartDate,
                    EndDate = t.EndDate,
                    Status = t.Status,
                    Rules = t.Rules,
                    IsFull = t.Participants.Count >= t.MaxParticipants,
                    RegistrationEndDate = t.StartDate.AddHours(-1) // Регистрация заканчивается за час до начала
                })
                .ToListAsync();
            
            // Проверяем регистрацию пользователя для каждого турнира
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                var userIdInt = int.Parse(userId);
                var userRegistrations = await _context.TournamentParticipants
                    .Where(tp => tp.UserId == userIdInt)
                    .Select(tp => tp.TournamentId)
                    .ToListAsync();
                
                foreach (var tournament in tournaments)
                {
                    tournament.IsRegistered = userRegistrations.Contains(tournament.TournamentId);
                }
            }
            
            return Ok(new ApiResponse<List<TournamentDto>>(
                success: true,
                message: $"Найдено {tournaments.Count} турниров",
                data: tournaments
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка турниров");
            return StatusCode(500, new ApiResponse<List<TournamentDto>>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<TournamentDetailsDto>>> GetTournament(int id)
    {
        try
        {
            var tournament = await _context.Tournaments
                .Include(t => t.Participants)
                .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(t => t.TournamentId == id);
            
            if (tournament == null)
            {
                return NotFound(new ApiResponse<TournamentDetailsDto>(
                    success: false,
                    message: "Турнир не найден"
                ));
            }
            
            // Проверяем регистрацию текущего пользователя
            var isRegistered = false;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                var userIdInt = int.Parse(userId);
                isRegistered = tournament.Participants.Any(p => p.UserId == userIdInt);
            }
            
            var details = new TournamentDetailsDto
            {
                TournamentId = tournament.TournamentId,
                Name = tournament.Name,
                GameName = tournament.GameName,
                Description = tournament.Description,
                MaxParticipants = tournament.MaxParticipants,
                CurrentParticipants = tournament.Participants.Count,
                EntryFee = tournament.EntryFee,
                PrizePool = tournament.PrizePool,
                StartDate = tournament.StartDate,
                EndDate = tournament.EndDate,
                Status = tournament.Status,
                Rules = tournament.Rules,
                IsFull = tournament.Participants.Count >= tournament.MaxParticipants,
                IsRegistered = isRegistered,
                RegistrationEndDate = tournament.StartDate.AddHours(-1),
                Participants = tournament.Participants
                    .OrderBy(p => p.CreatedAt)
                    .Select(p => new TournamentParticipantDto
                    {
                        UserId = p.UserId,
                        UserName = p.User.FullName,
                        TeamName = p.TeamName,
                        Status = p.Status,
                        RegisteredAt = p.CreatedAt
                    })
                    .ToList()
            };
            
            return Ok(new ApiResponse<TournamentDetailsDto>(
                success: true,
                message: "OK",
                data: details
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении турнира ID: {TournamentId}", id);
            return StatusCode(500, new ApiResponse<TournamentDetailsDto>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost("{id}/register")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<string>>> RegisterForTournament(int id, [FromBody] TournamentRegistrationDto registration)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _context.Users.FindAsync(userId);
            
            if (user == null)
            {
                return Unauthorized(new ApiResponse<string>(
                    success: false,
                    message: "Пользователь не найден"
                ));
            }
            
            var tournament = await _context.Tournaments
                .Include(t => t.Participants)
                .FirstOrDefaultAsync(t => t.TournamentId == id);
            
            if (tournament == null)
            {
                return NotFound(new ApiResponse<string>(
                    success: false,
                    message: "Турнир не найден"
                ));
            }
            
            if (tournament.Status != "upcoming")
            {
                return BadRequest(new ApiResponse<string>(
                    success: false,
                    message = $"Регистрация невозможна. Статус турнира: {tournament.Status}"
                ));
            }
            
            if (DateTime.UtcNow > tournament.StartDate.AddHours(-1))
            {
                return BadRequest(new ApiResponse<string>(
                    success: false,
                    message = "Регистрация закрыта. Турнир начинается менее чем через час."
                ));
            }
            
            if (tournament.Participants.Count >= tournament.MaxParticipants)
            {
                return BadRequest(new ApiResponse<string>(
                    success: false,
                    message = "Турнир полностью заполнен"
                ));
            }
            
            // Проверяем, не зарегистрирован ли уже пользователь
            if (tournament.Participants.Any(p => p.UserId == userId))
            {
                return BadRequest(new ApiResponse<string>(
                    success: false,
                    message = "Вы уже зарегистрированы на этот турнир"
                ));
            }
            
            // Проверяем баланс для платного турнира
            if (tournament.EntryFee > 0)
            {
                if (user.Balance < tournament.EntryFee)
                {
                    return BadRequest(new ApiResponse<string>(
                        success: false,
                        message = $"Недостаточно средств. Взнос: {tournament.EntryFee} руб., доступно: {user.Balance} руб."
                    ));
                }
                
                // Списываем взнос
                user.Balance -= tournament.EntryFee;
                
                // Добавляем взнос к призовому фонду
                tournament.PrizePool += tournament.EntryFee;
                
                // Создаем транзакцию
                var transaction = new Transaction
                {
                    UserId = userId,
                    Type = "payment",
                    Amount = -tournament.EntryFee,
                    PaymentMethod = "balance",
                    Status = "completed",
                    Description = $"Взнос за участие в турнире: {tournament.Name}",
                    CreatedAt = DateTime.UtcNow
                };
                
                await _context.Transactions.AddAsync(transaction);
            }
            
            // Регистрируем участника
            var participant = new TournamentParticipant
            {
                TournamentId = id,
                UserId = userId,
                TeamName = registration.TeamName,
                Status = "registered",
                CreatedAt = DateTime.UtcNow
            };
            
            await _context.TournamentParticipants.AddAsync(participant);
            
            // Создаем уведомление
            var notification = new Notification
            {
                UserId = userId,
                Title = "Регистрация на турнир",
                Message = $"Вы успешно зарегистрировались на турнир \"{tournament.Name}\". Начало: {tournament.StartDate:dd.MM.yyyy HH:mm}",
                Type = "tournament",
                RelatedId = tournament.TournamentId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            
            await _context.Notifications.AddAsync(notification);
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Пользователь {UserId} зарегистрировался на турнир {TournamentId}", 
                userId, id);
            
            return Ok(new ApiResponse<string>(
                success: true,
                message = "Вы успешно зарегистрировались на турнир"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при регистрации на турнир ID: {TournamentId}", id);
            return StatusCode(500, new ApiResponse<string>(
                success: false,
                message = "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost("{id}/unregister")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<string>>> UnregisterFromTournament(int id)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _context.Users.FindAsync(userId);
            
            if (user == null)
            {
                return Unauthorized(new ApiResponse<string>(
                    success: false,
                    message: "Пользователь не найден"
                ));
            }
            
            var tournament = await _context.Tournaments
                .Include(t => t.Participants)
                .FirstOrDefaultAsync(t => t.TournamentId == id);
            
            if (tournament == null)
            {
                return NotFound(new ApiResponse<string>(
                    success: false,
                    message: "Турнир не найден"
                ));
            }
            
            var participant = tournament.Participants
                .FirstOrDefault(p => p.UserId == userId);
            
            if (participant == null)
            {
                return BadRequest(new ApiResponse<string>(
                    success: false,
                    message = "Вы не зарегистрированы на этот турнир"
                ));
            }
            
            if (DateTime.UtcNow > tournament.StartDate.AddHours(-2))
            {
                return BadRequest(new ApiResponse<string>(
                    success: false,
                    message = "Отмена регистрации невозможна менее чем за 2 часа до начала турнира"
                ));
            }
            
            // Возвращаем взнос, если турнир платный
            if (tournament.EntryFee > 0)
            {
                user.Balance += tournament.EntryFee;
                tournament.PrizePool -= tournament.EntryFee;
                
                // Создаем транзакцию возврата
                var transaction = new Transaction
                {
                    UserId = userId,
                    Type = "refund",
                    Amount = tournament.EntryFee,
                    PaymentMethod = "balance",
                    Status = "completed",
                    Description = $"Возврат взноса за отмену регистрации на турнир: {tournament.Name}",
                    CreatedAt = DateTime.UtcNow
                };
                
                await _context.Transactions.AddAsync(transaction);
            }
            
            // Удаляем участника
            _context.TournamentParticipants.Remove(participant);
            
            // Создаем уведомление
            var notification = new Notification
            {
                UserId = userId,
                Title = "Отмена регистрации на турнир",
                Message = $"Вы отменили регистрацию на турнир \"{tournament.Name}\"",
                Type = "tournament",
                RelatedId = tournament.TournamentId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            
            await _context.Notifications.AddAsync(notification);
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Пользователь {UserId} отменил регистрацию на турнир {TournamentId}", 
                userId, id);
            
            return Ok(new ApiResponse<string>(
                success: true,
                message = "Регистрация на турнир отменена"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отмене регистрации на турнир ID: {TournamentId}", id);
            return StatusCode(500, new ApiResponse<string>(
                success: false,
                message = "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("my")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<List<TournamentDto>>>> GetMyTournaments()
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var tournaments = await _context.TournamentParticipants
                .Where(tp => tp.UserId == userId)
                .Include(tp => tp.Tournament)
                .Select(tp => new TournamentDto
                {
                    TournamentId = tp.Tournament.TournamentId,
                    Name = tp.Tournament.Name,
                    GameName = tp.Tournament.GameName,
                    Description = tp.Tournament.Description,
                    MaxParticipants = tp.Tournament.MaxParticipants,
                    CurrentParticipants = tp.Tournament.Participants.Count,
                    EntryFee = tp.Tournament.EntryFee,
                    PrizePool = tp.Tournament.PrizePool,
                    StartDate = tp.Tournament.StartDate,
                    EndDate = tp.Tournament.EndDate,
                    Status = tp.Tournament.Status,
                    Rules = tp.Tournament.Rules,
                    IsFull = tp.Tournament.Participants.Count >= tp.Tournament.MaxParticipants,
                    IsRegistered = true,
                    ParticipantStatus = tp.Status,
                    RegistrationEndDate = tp.Tournament.StartDate.AddHours(-1)
                })
                .OrderByDescending(t => t.StartDate)
                .ToListAsync();
            
            return Ok(new ApiResponse<List<TournamentDto>>(
                success: true,
                message = $"Вы участвуете в {tournaments.Count} турнирах",
                data: tournaments
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении турниров пользователя");
            return StatusCode(500, new ApiResponse<List<TournamentDto>>(
                success: false,
                message = "Внутренняя ошибка сервера"
            ));
        }
    }
}

public class TournamentRegistrationDto
{
    public string? TeamName { get; set; }
}

public class TournamentDto
{
    public int TournamentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string GameName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int MaxParticipants { get; set; }
    public int CurrentParticipants { get; set; }
    public decimal EntryFee { get; set; }
    public decimal PrizePool { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Rules { get; set; }
    public bool IsFull { get; set; }
    public bool IsRegistered { get; set; }
    public string? ParticipantStatus { get; set; }
    public DateTime RegistrationEndDate { get; set; }
}

public class TournamentDetailsDto : TournamentDto
{
    public List<TournamentParticipantDto> Participants { get; set; } = new();
}

public class TournamentParticipantDto
{
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? TeamName { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime RegisteredAt { get; set; }
}