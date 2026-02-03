using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nicotin.API.Data;
using Nicotin.API.DTOs.Auth;
using Nicotin.API.Models;
using Nicotin.API.Services.Auth;
using System.Security.Claims;

namespace Nicotin.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ITokenService _tokenService;
    private readonly ILogger<AuthController> _logger;
    
    public AuthController(
        ApplicationDbContext context,
        ITokenService tokenService,
        ILogger<AuthController> logger)
    {
        _context = context;
        _tokenService = tokenService;
        _logger = logger;
    }
    
    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(LoginDto loginDto)
    {
        try
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => 
                    u.Username == loginDto.Username || 
                    u.Email == loginDto.Username);
                    
            if (user == null || !BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash))
            {
                return BadRequest(new ApiResponse<AuthResponse>(
                    success: false, 
                    message: "Неверный логин или пароль"
                ));
            }
            
            if (!user.IsActive)
            {
                return BadRequest(new ApiResponse<AuthResponse>(
                    success: false,
                    message: "Аккаунт заблокирован. Обратитесь к администратору."
                ));
            }
            
            var token = _tokenService.GenerateToken(user);
            
            var response = new AuthResponse
            {
                UserId = user.UserId,
                Username = user.Username,
                Email = user.Email,
                FullName = user.FullName,
                Phone = user.Phone,
                Balance = user.Balance,
                LoyaltyPoints = user.LoyaltyPoints,
                IsAdmin = user.IsAdmin,
                Token = token
            };
            
            _logger.LogInformation("Пользователь {Username} успешно авторизовался", user.Username);
            
            return Ok(new ApiResponse<AuthResponse>(
                success: true,
                message: "Успешная авторизация",
                data: response
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при авторизации пользователя {Username}", loginDto.Username);
            return StatusCode(500, new ApiResponse<AuthResponse>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register(RegisterDto registerDto)
    {
        try
        {
            // Проверка уникальности
            if (await _context.Users.AnyAsync(u => u.Username == registerDto.Username))
            {
                return BadRequest(new ApiResponse<AuthResponse>(
                    success: false,
                    message: "Имя пользователя уже занято"
                ));
            }
            
            if (await _context.Users.AnyAsync(u => u.Email == registerDto.Email))
            {
                return BadRequest(new ApiResponse<AuthResponse>(
                    success: false,
                    message: "Email уже используется"
                ));
            }
            
            if (await _context.Users.AnyAsync(u => u.Phone == registerDto.Phone))
            {
                return BadRequest(new ApiResponse<AuthResponse>(
                    success: false,
                    message: "Телефон уже используется"
                ));
            }
            
            var user = new User
            {
                Username = registerDto.Username,
                Email = registerDto.Email,
                Phone = registerDto.Phone,
                FullName = registerDto.FullName,
                BirthDate = registerDto.BirthDate,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            
            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();
            
            // Создание приветственного промокода
            var welcomePromo = new Promotion
            {
                Code = $"WELCOME{user.UserId:D6}",
                Name = "Добро пожаловать в Nicotin!",
                Description = "Приветственный бонус 100 руб. на первый заказ",
                DiscountType = "fixed",
                DiscountValue = 100,
                StartDate = DateTime.UtcNow,
                EndDate = DateTime.UtcNow.AddMonths(1),
                UsageLimit = 1,
                IsActive = true
            };
            
            await _context.Promotions.AddAsync(welcomePromo);
            
            // Создание приветственного уведомления
            var notification = new Notification
            {
                UserId = user.UserId,
                Title = "Добро пожаловать!",
                Message = "Спасибо за регистрацию в Nicotin PC Club. Вам доступен промокод WELCOME на 100 рублей.",
                Type = "system",
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            
            await _context.Notifications.AddAsync(notification);
            await _context.SaveChangesAsync();
            
            var token = _tokenService.GenerateToken(user);
            
            var response = new AuthResponse
            {
                UserId = user.UserId,
                Username = user.Username,
                Email = user.Email,
                FullName = user.FullName,
                Phone = user.Phone,
                Balance = user.Balance,
                LoyaltyPoints = user.LoyaltyPoints,
                IsAdmin = user.IsAdmin,
                Token = token
            };
            
            _logger.LogInformation("Зарегистрирован новый пользователь {Username} (ID: {UserId})", 
                user.Username, user.UserId);
            
            return Ok(new ApiResponse<AuthResponse>(
                success: true,
                message: "Регистрация успешна!",
                data: response
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при регистрации пользователя {Username}", registerDto.Username);
            return StatusCode(500, new ApiResponse<AuthResponse>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("profile")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> GetProfile()
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == userId);
                
            if (user == null)
            {
                return Unauthorized(new ApiResponse<AuthResponse>(
                    success: false,
                    message: "Пользователь не найден"
                ));
            }
            
            var response = new AuthResponse
            {
                UserId = user.UserId,
                Username = user.Username,
                Email = user.Email,
                FullName = user.FullName,
                Phone = user.Phone,
                Balance = user.Balance,
                LoyaltyPoints = user.LoyaltyPoints,
                IsAdmin = user.IsAdmin,
                Token = string.Empty // Не возвращаем токен повторно
            };
            
            return Ok(new ApiResponse<AuthResponse>(
                success: true,
                message: "OK",
                data: response
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении профиля пользователя");
            return StatusCode(500, new ApiResponse<AuthResponse>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost("logout")]
    [Authorize]
    public ActionResult<ApiResponse<string>> Logout()
    {
        // В JWT-аутентификации logout происходит на клиенте
        return Ok(new ApiResponse<string>(
            success: true,
            message: "Успешный выход из системы"
        ));
    }
}