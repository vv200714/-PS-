using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nicotin.API.Data;
using Nicotin.API.DTOs.Transactions;
using Nicotin.API.Models;
using System.Security.Claims;

namespace Nicotin.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<TransactionsController> _logger;
    
    public TransactionsController(
        ApplicationDbContext context,
        ILogger<TransactionsController> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<TransactionDto>>>> GetTransactions(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string? type = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var query = _context.Transactions
                .Where(t => t.UserId == userId)
                .AsQueryable();
            
            if (fromDate.HasValue)
            {
                query = query.Where(t => t.CreatedAt >= fromDate.Value);
            }
            
            if (toDate.HasValue)
            {
                query = query.Where(t => t.CreatedAt <= toDate.Value);
            }
            
            if (!string.IsNullOrEmpty(type))
            {
                query = query.Where(t => t.Type == type);
            }
            
            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            
            var transactions = await query
                .OrderByDescending(t => t.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new TransactionDto
                {
                    TransactionId = t.TransactionId,
                    Type = t.Type,
                    Amount = t.Amount,
                    PaymentMethod = t.PaymentMethod,
                    Status = t.Status,
                    Description = t.Description,
                    CreatedAt = t.CreatedAt,
                    BookingId = t.BookingId,
                    OrderId = t.OrderId,
                    GamingSessionId = t.GamingSessionId,
                    IsPositive = t.Amount > 0
                })
                .ToListAsync();
            
            var response = new TransactionListResponse
            {
                Transactions = transactions,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages
            };
            
            return Ok(new ApiResponse<TransactionListResponse>(
                success: true,
                message: $"Найдено {totalCount} транзакций",
                data: response
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка транзакций");
            return StatusCode(500, new ApiResponse<TransactionListResponse>(
                success: false,
                message: "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpPost("deposit")]
    public async Task<ActionResult<ApiResponse<TransactionDto>>> Deposit([FromBody] DepositRequest request)
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _context.Users.FindAsync(userId);
            
            if (user == null)
            {
                return Unauthorized(new ApiResponse<TransactionDto>(
                    success: false,
                    message: "Пользователь не найден"
                ));
            }
            
            if (request.Amount < 100 || request.Amount > 50000)
            {
                return BadRequest(new ApiResponse<TransactionDto>(
                    success: false,
                    message = "Сумма пополнения должна быть от 100 до 50 000 рублей"
                ));
            }
            
            // В реальном приложении здесь была бы интеграция с платежной системой
            // Для демо просто добавляем средства
            
            // Создаем транзакцию
            var transaction = new Transaction
            {
                UserId = userId,
                Type = "deposit",
                Amount = request.Amount,
                PaymentMethod = request.PaymentMethod,
                Status = "completed",
                Description = $"Пополнение баланса через {request.PaymentMethod}",
                CreatedAt = DateTime.UtcNow
            };
            
            // Обновляем баланс пользователя
            user.Balance += request.Amount;
            
            await _context.Transactions.AddAsync(transaction);
            await _context.SaveChangesAsync();
            
            var transactionDto = new TransactionDto
            {
                TransactionId = transaction.TransactionId,
                Type = transaction.Type,
                Amount = transaction.Amount,
                PaymentMethod = transaction.PaymentMethod,
                Status = transaction.Status,
                Description = transaction.Description,
                CreatedAt = transaction.CreatedAt,
                IsPositive = true
            };
            
            _logger.LogInformation("Пользователь {UserId} пополнил баланс на {Amount} руб.", 
                userId, request.Amount);
            
            return Ok(new ApiResponse<TransactionDto>(
                success: true,
                message = "Баланс успешно пополнен",
                data = transactionDto
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при пополнении баланса");
            return StatusCode(500, new ApiResponse<TransactionDto>(
                success: false,
                message = "Внутренняя ошибка сервера"
            ));
        }
    }
    
    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponse<TransactionSummaryDto>>> GetSummary()
    {
        try
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            
            var today = DateTime.UtcNow.Date;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var yearStart = new DateTime(today.Year, 1, 1);
            
            var transactions = await _context.Transactions
                .Where(t => t.UserId == userId)
                .ToListAsync();
            
            var summary = new TransactionSummaryDto
            {
                CurrentBalance = await _context.Users
                    .Where(u => u.UserId == userId)
                    .Select(u => u.Balance)
                    .FirstOrDefaultAsync(),
                
                TotalDeposits = transactions
                    .Where(t => t.Type == "deposit" && t.Status == "completed")
                    .Sum(t => t.Amount),
                
                TotalSpent = Math.Abs(transactions
                    .Where(t => (t.Type == "payment" || t.Type == "reservation") && 
                               t.Status == "completed")
                    .Sum(t => t.Amount)),
                
                DepositsThisMonth = transactions
                    .Where(t => t.Type == "deposit" && 
                               t.Status == "completed" && 
                               t.CreatedAt >= monthStart)
                    .Sum(t => t.Amount),
                
                SpentThisMonth = Math.Abs(transactions
                    .Where(t => (t.Type == "payment" || t.Type == "reservation") && 
                               t.Status == "completed" && 
                               t.CreatedAt >= monthStart)
                    .Sum(t => t.Amount)),
                
                LastTransaction = transactions
                    .OrderByDescending(t => t.CreatedAt)
                    .Select(t => new TransactionDto
                    {
                        TransactionId = t.TransactionId,
                        Type = t.Type,
                        Amount = t.Amount,
                        PaymentMethod = t.PaymentMethod,
                        Status = t.Status,
                        Description = t.Description,
                        CreatedAt = t.CreatedAt,
                        IsPositive = t.Amount > 0
                    })
                    .FirstOrDefault()
            };
            
            return Ok(new ApiResponse<TransactionSummaryDto>(
                success: true,
                message = "OK",
                data = summary
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении сводки по транзакциям");
            return StatusCode(500, new ApiResponse<TransactionSummaryDto>(
                success: false,
                message = "Внутренняя ошибка сервера"
            ));
        }
    }
}

public class DepositRequest
{
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = "card";
}

public class TransactionListResponse
{
    public List<TransactionDto> Transactions { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}

public class TransactionSummaryDto
{
    public decimal CurrentBalance { get; set; }
    public decimal TotalDeposits { get; set; }
    public decimal TotalSpent { get; set; }
    public decimal DepositsThisMonth { get; set; }
    public decimal SpentThisMonth { get; set; }
    public TransactionDto? LastTransaction { get; set; }
}
   