using Nicotin.Client.Models;

namespace Nicotin.Client.Services.Api;

public interface IApiService
{
    // Auth
    Task<(bool Success, string Message, User? User)> LoginAsync(string username, string password);
    Task<(bool Success, string Message, User? User)> RegisterAsync(User user, string password);
    Task<User?> GetUserProfileAsync();
    Task<bool> LogoutAsync();
    
    // Computers
    Task<List<Computer>> GetComputersAsync(string? status = null, string? room = null, int? configId = null);
    Task<Computer?> GetComputerDetailsAsync(int pcId);
    Task<List<string>> GetRoomsAsync();
    Task<List<PcConfiguration>> GetConfigurationsAsync();
    Task<(bool Success, string Message, GamingSession? Session)> StartSessionAsync(int pcId);
    Task<(bool Success, string Message, SessionEndResponse? Response)> EndSessionAsync(int pcId);
    
    // Bookings
    Task<List<Booking>> GetUserBookingsAsync(string? status = null);
    Task<Booking?> GetBookingAsync(int bookingId);
    Task<(bool Success, string Message, Booking? Booking)> CreateBookingAsync(Booking booking);
    Task<(bool Success, string Message)> CancelBookingAsync(int bookingId, string reason);
    Task<List<AvailableSlot>> GetAvailableSlotsAsync(int pcId, DateTime date);
    
    // Products & Orders
    Task<List<Product>> GetProductsAsync(string? category = null, string? search = null);
    Task<List<string>> GetProductCategoriesAsync();
    Task<List<Order>> GetUserOrdersAsync(string? status = null);
    Task<Order?> GetOrderAsync(int orderId);
    Task<(bool Success, string Message, Order? Order)> CreateOrderAsync(Order order);
    Task<(bool Success, string Message)> CancelOrderAsync(int orderId);
    
    // Transactions
    Task<List<Transaction>> GetTransactionsAsync(int page = 1, int pageSize = 20);
    Task<TransactionSummary?> GetTransactionSummaryAsync();
    Task<(bool Success, string Message, Transaction? Transaction)> DepositAsync(decimal amount, string paymentMethod);
    
    // Tournaments
    Task<List<Tournament>> GetTournamentsAsync(string? status = null, string? game = null);
    Task<Tournament?> GetTournamentAsync(int tournamentId);
    Task<(bool Success, string Message)> RegisterForTournamentAsync(int tournamentId, string? teamName);
    Task<(bool Success, string Message)> UnregisterFromTournamentAsync(int tournamentId);
    Task<List<Tournament>> GetMyTournamentsAsync();
    
    // Notifications
    Task<List<Notification>> GetNotificationsAsync(bool unreadOnly = false);
    Task<int> GetUnreadCountAsync();
    Task<bool> MarkNotificationAsReadAsync(int notificationId);
    Task<bool> MarkAllNotificationsAsReadAsync();
    
    // Misc
    Task<bool> CheckConnectionAsync();
    void SetAuthToken(string token);
}

public class GamingSession
{
    public int SessionId { get; set; }
    public int UserId { get; set; }
    public int PcId { get; set; }
    public string ComputerName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int? TotalMinutes { get; set; }
    public decimal? TotalCost { get; set; }
    public string? PaymentMethod { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class AvailableSlot
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal DurationHours { get; set; }
    public bool IsAvailable { get; set; }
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

public class TransactionSummary
{
    public decimal CurrentBalance { get; set; }
    public decimal TotalDeposits { get; set; }
    public decimal TotalSpent { get; set; }
    public decimal DepositsThisMonth { get; set; }
    public decimal SpentThisMonth { get; set; }
    public Transaction? LastTransaction { get; set; }
}