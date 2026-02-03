using Nicotin.API.Models;

namespace Nicotin.API.Services.Payment;

public interface IPaymentService
{
    Task<Transaction> ProcessDepositAsync(int userId, decimal amount, string paymentMethod);
    Task<Transaction> ProcessPaymentAsync(int userId, decimal amount, string description);
    Task<Transaction> ProcessRefundAsync(int userId, decimal amount, string description);
    Task<bool> ValidatePaymentAsync(string paymentId);
}

public class PaymentService : IPaymentService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PaymentService> _logger;
    
    public PaymentService(
        ApplicationDbContext context,
        ILogger<PaymentService> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    public async Task<Transaction> ProcessDepositAsync(int userId, decimal amount, string paymentMethod)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) throw new ArgumentException("Пользователь не найден");
        
        if (amount < 100 || amount > 50000)
            throw new ArgumentException("Сумма должна быть от 100 до 50 000 руб.");
        
        // В реальном приложении здесь будет интеграция с платежной системой
        // Для демо просто добавляем средства
        
        var transaction = new Transaction
        {
            UserId = userId,
            Type = "deposit",
            Amount = amount,
            PaymentMethod = paymentMethod,
            Status = "completed",
            Description = $"Пополнение баланса через {paymentMethod}",
            CreatedAt = DateTime.UtcNow
        };
        
        user.Balance += amount;
        
        await _context.Transactions.AddAsync(transaction);
        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Пользователь {UserId} пополнил баланс на {Amount} руб.", userId, amount);
        
        return transaction;
    }
    
    public async Task<Transaction> ProcessPaymentAsync(int userId, decimal amount, string description)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) throw new ArgumentException("Пользователь не найден");
        
        if (user.Balance < amount)
            throw new InvalidOperationException("Недостаточно средств на балансе");
        
        var transaction = new Transaction
        {
            UserId = userId,
            Type = "payment",
            Amount = -amount,
            PaymentMethod = "balance",
            Status = "completed",
            Description = description,
            CreatedAt = DateTime.UtcNow
        };
        
        user.Balance -= amount;
        
        await _context.Transactions.AddAsync(transaction);
        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Списание {Amount} руб. с баланса пользователя {UserId}", amount, userId);
        
        return transaction;
    }
    
    public async Task<Transaction> ProcessRefundAsync(int userId, decimal amount, string description)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) throw new ArgumentException("Пользователь не найден");
        
        var transaction = new Transaction
        {
            UserId = userId,
            Type = "refund",
            Amount = amount,
            PaymentMethod = "balance",
            Status = "completed",
            Description = description,
            CreatedAt = DateTime.UtcNow
        };
        
        user.Balance += amount;
        
        await _context.Transactions.AddAsync(transaction);
        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Возврат {Amount} руб. на баланс пользователя {UserId}", amount, userId);
        
        return transaction;
    }
    
    public async Task<bool> ValidatePaymentAsync(string paymentId)
    {
        // В реальном приложении здесь будет проверка статуса платежа
        // через API платежной системы
        await Task.Delay(100); // Имитация асинхронной операции
        
        return true; // Для демо всегда возвращаем true
    }
}