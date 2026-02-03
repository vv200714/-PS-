using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using Nicotin.Client.Services.Auth;
using Nicotin.Client.Services.Storage;

namespace Nicotin.Client.Services.Api;

public class ApiService : IApiService
{
    private readonly HttpClient _httpClient;
    private readonly IAuthService _authService;
    private readonly IStorageService _storageService;
    private readonly IConnectivity _connectivity;
    private readonly ILogger<ApiService> _logger;
    
    private const string BaseUrl = "https://api.nicotin.club/api";
    private bool _isInitialized;
    
    public ApiService(
        HttpClient httpClient,
        IAuthService authService,
        IStorageService storageService,
        IConnectivity connectivity,
        ILogger<ApiService> logger)
    {
        _httpClient = httpClient;
        _authService = authService;
        _storageService = storageService;
        _connectivity = connectivity;
        _logger = logger;
        
        InitializeHttpClient();
    }
    
    private void InitializeHttpClient()
    {
        if (_isInitialized) return;
        
        _httpClient.BaseAddress = new Uri(BaseUrl);
        _httpClient.DefaultRequestHeaders.Accept.Clear();
        _httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));
        
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
        _isInitialized = true;
    }
    
    private async Task AddAuthHeaderAsync()
    {
        var token = await _authService.GetTokenAsync();
        if (!string.IsNullOrEmpty(token))
        {
            _httpClient.DefaultRequestHeaders.Authorization = 
                new AuthenticationHeaderValue("Bearer", token);
        }
    }
    
    private async Task<T?> ExecuteRequestAsync<T>(Func<Task<HttpResponseMessage>> requestFunc)
    {
        try
        {
            if (_connectivity.NetworkAccess != NetworkAccess.Internet)
            {
                throw new Exception("Отсутствует подключение к интернету");
            }
            
            var response = await requestFunc();
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonConvert.DeserializeObject<ApiResponse<T>>(content);
                
                if (apiResponse?.Success == true)
                {
                    return apiResponse.Data;
                }
                else
                {
                    throw new Exception(apiResponse?.Message ?? "Ошибка сервера");
                }
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                await _authService.LogoutAsync();
                throw new Exception("Сессия истекла. Пожалуйста, войдите снова.");
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                var errorResponse = JsonConvert.DeserializeObject<ApiResponse<object>>(errorContent);
                throw new Exception(errorResponse?.Message ?? $"Ошибка: {response.StatusCode}");
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Ошибка HTTP запроса");
            throw new Exception("Ошибка подключения к серверу. Проверьте соединение.");
        }
        catch (TaskCanceledException)
        {
            throw new Exception("Время ожидания ответа истекло");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка выполнения запроса");
            throw;
        }
    }
    
    // Auth
    public async Task<(bool Success, string Message, User? User)> LoginAsync(string username, string password)
    {
        try
        {
            var loginData = new { username, password };
            var json = JsonConvert.SerializeObject(loginData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync($"{BaseUrl}/auth/login", content);
            
            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonConvert.DeserializeObject<ApiResponse<AuthResponse>>(responseContent);
                
                if (apiResponse?.Success == true && apiResponse.Data != null)
                {
                    var user = new User
                    {
                        UserId = apiResponse.Data.UserId,
                        Username = apiResponse.Data.Username,
                        Email = apiResponse.Data.Email,
                        FullName = apiResponse.Data.FullName,
                        Phone = apiResponse.Data.Phone,
                        Balance = apiResponse.Data.Balance,
                        LoyaltyPoints = apiResponse.Data.LoyaltyPoints,
                        IsAdmin = apiResponse.Data.IsAdmin,
                        Token = apiResponse.Data.Token
                    };
                    
                    await _authService.SaveTokenAsync(apiResponse.Data.Token);
                    await _authService.SaveUserAsync(user);
                    
                    return (true, apiResponse.Message, user);
                }
            }
            
            var errorContent = await response.Content.ReadAsStringAsync();
            var errorResponse = JsonConvert.DeserializeObject<ApiResponse<object>>(errorContent);
            
            return (false, errorResponse?.Message ?? "Ошибка авторизации", null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при авторизации");
            return (false, ex.Message, null);
        }
    }
    
    public async Task<(bool Success, string Message, User? User)> RegisterAsync(User user, string password)
    {
        try
        {
            var registerData = new
            {
                user.Username,
                user.Email,
                user.Phone,
                user.FullName,
                password,
                confirmPassword = password,
                user.BirthDate
            };
            
            var json = JsonConvert.SerializeObject(registerData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync($"{BaseUrl}/auth/register", content);
            
            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonConvert.DeserializeObject<ApiResponse<AuthResponse>>(responseContent);
                
                if (apiResponse?.Success == true && apiResponse.Data != null)
                {
                    var registeredUser = new User
                    {
                        UserId = apiResponse.Data.UserId,
                        Username = apiResponse.Data.Username,
                        Email = apiResponse.Data.Email,
                        FullName = apiResponse.Data.FullName,
                        Phone = apiResponse.Data.Phone,
                        Balance = apiResponse.Data.Balance,
                        LoyaltyPoints = apiResponse.Data.LoyaltyPoints,
                        IsAdmin = apiResponse.Data.IsAdmin,
                        Token = apiResponse.Data.Token
                    };
                    
                    await _authService.SaveTokenAsync(apiResponse.Data.Token);
                    await _authService.SaveUserAsync(registeredUser);
                    
                    return (true, apiResponse.Message, registeredUser);
                }
            }
            
            var errorContent = await response.Content.ReadAsStringAsync();
            var errorResponse = JsonConvert.DeserializeObject<ApiResponse<object>>(errorContent);
            
            return (false, errorResponse?.Message ?? "Ошибка регистрации", null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при регистрации");
            return (false, ex.Message, null);
        }
    }
    
    public async Task<User?> GetUserProfileAsync()
    {
        try
        {
            await AddAuthHeaderAsync();
            return await ExecuteRequestAsync<User>(() => _httpClient.GetAsync("auth/profile"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении профиля");
            return null;
        }
    }
    
    public async Task<bool> LogoutAsync()
    {
        try
        {
            await AddAuthHeaderAsync();
            var response = await ExecuteRequestAsync<object>(() => 
                _httpClient.PostAsync("auth/logout", null));
            
            await _authService.LogoutAsync();
            return true;
        }
        catch
        {
            await _authService.LogoutAsync();
            return false;
        }
    }
    
    // Computers
    public async Task<List<Computer>> GetComputersAsync(string? status = null, string? room = null, int? configId = null)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var queryParams = new List<string>();
            if (!string.IsNullOrEmpty(status)) queryParams.Add($"status={status}");
            if (!string.IsNullOrEmpty(room)) queryParams.Add($"room={room}");
            if (configId.HasValue) queryParams.Add($"configId={configId.Value}");
            
            var queryString = queryParams.Any() ? $"?{string.Join("&", queryParams)}" : "";
            
            return await ExecuteRequestAsync<List<Computer>>(() => 
                _httpClient.GetAsync($"computers{queryString}")) ?? new List<Computer>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении компьютеров");
            return new List<Computer>();
        }
    }
    
    public async Task<Computer?> GetComputerDetailsAsync(int pcId)
    {
        try
        {
            await AddAuthHeaderAsync();
            return await ExecuteRequestAsync<Computer>(() => 
                _httpClient.GetAsync($"computers/{pcId}"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении деталей компьютера {PcId}", pcId);
            return null;
        }
    }
    
    public async Task<List<string>> GetRoomsAsync()
    {
        try
        {
            await AddAuthHeaderAsync();
            return await ExecuteRequestAsync<List<string>>(() => 
                _httpClient.GetAsync("computers/rooms")) ?? new List<string>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка комнат");
            return new List<string>();
        }
    }
    
    public async Task<List<PcConfiguration>> GetConfigurationsAsync()
    {
        try
        {
            await AddAuthHeaderAsync();
            return await ExecuteRequestAsync<List<PcConfiguration>>(() => 
                _httpClient.GetAsync("computers/configurations")) ?? new List<PcConfiguration>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении конфигураций");
            return new List<PcConfiguration>();
        }
    }
    
    public async Task<(bool Success, string Message, GamingSession? Session)> StartSessionAsync(int pcId)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var response = await ExecuteRequestAsync<GamingSession>(() => 
                _httpClient.PostAsync($"computers/{pcId}/start-session", null));
            
            return (response != null, "Сессия начата", response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при запуске сессии на компьютере {PcId}", pcId);
            return (false, ex.Message, null);
        }
    }
    
    public async Task<(bool Success, string Message, SessionEndResponse? Response)> EndSessionAsync(int pcId)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var response = await ExecuteRequestAsync<SessionEndResponse>(() => 
                _httpClient.PostAsync($"computers/{pcId}/end-session", null));
            
            return (response != null, "Сессия завершена", response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при завершении сессии на компьютере {PcId}", pcId);
            return (false, ex.Message, null);
        }
    }
    
    // Bookings
    public async Task<List<Booking>> GetUserBookingsAsync(string? status = null)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var queryString = !string.IsNullOrEmpty(status) ? $"?status={status}" : "";
            return await ExecuteRequestAsync<List<Booking>>(() => 
                _httpClient.GetAsync($"bookings{queryString}")) ?? new List<Booking>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении бронирований");
            return new List<Booking>();
        }
    }
    
    public async Task<Booking?> GetBookingAsync(int bookingId)
    {
        try
        {
            await AddAuthHeaderAsync();
            return await ExecuteRequestAsync<Booking>(() => 
                _httpClient.GetAsync($"bookings/{bookingId}"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении бронирования {BookingId}", bookingId);
            return null;
        }
    }
    
    public async Task<(bool Success, string Message, Booking? Booking)> CreateBookingAsync(Booking booking)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var bookingData = new
            {
                booking.PcId,
                booking.StartTime,
                booking.EndTime
            };
            
            var json = JsonConvert.SerializeObject(bookingData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await ExecuteRequestAsync<Booking>(() => 
                _httpClient.PostAsync("bookings", content));
            
            return (response != null, "Бронирование создано", response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании бронирования");
            return (false, ex.Message, null);
        }
    }
    
    public async Task<(bool Success, string Message)> CancelBookingAsync(int bookingId, string reason)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var cancelData = new { reason };
            var json = JsonConvert.SerializeObject(cancelData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await ExecuteRequestAsync<string>(() => 
                _httpClient.PostAsync($"bookings/{bookingId}/cancel", content));
            
            return (true, response ?? "Бронирование отменено");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отмене бронирования {BookingId}", bookingId);
            return (false, ex.Message);
        }
    }
    
    public async Task<List<AvailableSlot>> GetAvailableSlotsAsync(int pcId, DateTime date)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var formattedDate = date.ToString("yyyy-MM-dd");
            return await ExecuteRequestAsync<List<AvailableSlot>>(() => 
                _httpClient.GetAsync($"bookings/available-slots/{pcId}?date={formattedDate}")) ?? new List<AvailableSlot>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении доступных слотов для компьютера {PcId}", pcId);
            return new List<AvailableSlot>();
        }
    }
    
    // Products & Orders
    public async Task<List<Product>> GetProductsAsync(string? category = null, string? search = null)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var queryParams = new List<string>();
            if (!string.IsNullOrEmpty(category)) queryParams.Add($"category={category}");
            if (!string.IsNullOrEmpty(search)) queryParams.Add($"search={search}");
            
            var queryString = queryParams.Any() ? $"?{string.Join("&", queryParams)}" : "";
            
            return await ExecuteRequestAsync<List<Product>>(() => 
                _httpClient.GetAsync($"products{queryString}")) ?? new List<Product>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении товаров");
            return new List<Product>();
        }
    }
    
    public async Task<List<string>> GetProductCategoriesAsync()
    {
        try
        {
            await AddAuthHeaderAsync();
            return await ExecuteRequestAsync<List<string>>(() => 
                _httpClient.GetAsync("products/categories")) ?? new List<string>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении категорий товаров");
            return new List<string>();
        }
    }
    
    public async Task<List<Order>> GetUserOrdersAsync(string? status = null)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var queryString = !string.IsNullOrEmpty(status) ? $"?status={status}" : "";
            return await ExecuteRequestAsync<List<Order>>(() => 
                _httpClient.GetAsync($"orders{queryString}")) ?? new List<Order>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении заказов");
            return new List<Order>();
        }
    }
    
    public async Task<Order?> GetOrderAsync(int orderId)
    {
        try
        {
            await AddAuthHeaderAsync();
            return await ExecuteRequestAsync<Order>(() => 
                _httpClient.GetAsync($"orders/{orderId}"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении заказа {OrderId}", orderId);
            return null;
        }
    }
    
    public async Task<(bool Success, string Message, Order? Order)> CreateOrderAsync(Order order)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var orderData = new
            {
                order.PcId,
                order.DeliveryToSeat,
                order.Notes,
                Items = order.Items.Select(i => new
                {
                    i.ProductId,
                    i.Quantity,
                    i.SpecialInstructions
                }).ToList()
            };
            
            var json = JsonConvert.SerializeObject(orderData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await ExecuteRequestAsync<Order>(() => 
                _httpClient.PostAsync("orders", content));
            
            return (response != null, "Заказ создан", response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании заказа");
            return (false, ex.Message, null);
        }
    }
    
    public async Task<(bool Success, string Message)> CancelOrderAsync(int orderId)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var response = await ExecuteRequestAsync<string>(() => 
                _httpClient.PostAsync($"orders/{orderId}/cancel", null));
            
            return (true, response ?? "Заказ отменен");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отмене заказа {OrderId}", orderId);
            return (false, ex.Message);
        }
    }
    
    // Transactions
    public async Task<List<Transaction>> GetTransactionsAsync(int page = 1, int pageSize = 20)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            return await ExecuteRequestAsync<List<Transaction>>(() => 
                _httpClient.GetAsync($"transactions?page={page}&pageSize={pageSize}")) ?? new List<Transaction>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении транзакций");
            return new List<Transaction>();
        }
    }
    
    public async Task<TransactionSummary?> GetTransactionSummaryAsync()
    {
        try
        {
            await AddAuthHeaderAsync();
            return await ExecuteRequestAsync<TransactionSummary>(() => 
                _httpClient.GetAsync("transactions/summary"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении сводки по транзакциям");
            return null;
        }
    }
    
    public async Task<(bool Success, string Message, Transaction? Transaction)> DepositAsync(decimal amount, string paymentMethod)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var depositData = new { amount, paymentMethod };
            var json = JsonConvert.SerializeObject(depositData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await ExecuteRequestAsync<Transaction>(() => 
                _httpClient.PostAsync("transactions/deposit", content));
            
            return (response != null, "Баланс пополнен", response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при пополнении баланса");
            return (false, ex.Message, null);
        }
    }
    
    // Tournaments
    public async Task<List<Tournament>> GetTournamentsAsync(string? status = null, string? game = null)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var queryParams = new List<string>();
            if (!string.IsNullOrEmpty(status)) queryParams.Add($"status={status}");
            if (!string.IsNullOrEmpty(game)) queryParams.Add($"game={game}");
            
            var queryString = queryParams.Any() ? $"?{string.Join("&", queryParams)}" : "";
            
            return await ExecuteRequestAsync<List<Tournament>>(() => 
                _httpClient.GetAsync($"tournaments{queryString}")) ?? new List<Tournament>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении турниров");
            return new List<Tournament>();
        }
    }
    
    public async Task<Tournament?> GetTournamentAsync(int tournamentId)
    {
        try
        {
            await AddAuthHeaderAsync();
            return await ExecuteRequestAsync<Tournament>(() => 
                _httpClient.GetAsync($"tournaments/{tournamentId}"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении турнира {TournamentId}", tournamentId);
            return null;
        }
    }
    
    public async Task<(bool Success, string Message)> RegisterForTournamentAsync(int tournamentId, string? teamName)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var registrationData = new { teamName };
            var json = JsonConvert.SerializeObject(registrationData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await ExecuteRequestAsync<string>(() => 
                _httpClient.PostAsync($"tournaments/{tournamentId}/register", content));
            
            return (true, response ?? "Регистрация успешна");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при регистрации на турнир {TournamentId}", tournamentId);
            return (false, ex.Message);
        }
    }
    
    public async Task<(bool Success, string Message)> UnregisterFromTournamentAsync(int tournamentId)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var response = await ExecuteRequestAsync<string>(() => 
                _httpClient.PostAsync($"tournaments/{tournamentId}/unregister", null));
            
            return (true, response ?? "Регистрация отменена");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отмене регистрации на турнир {TournamentId}", tournamentId);
            return (false, ex.Message);
        }
    }
    
    public async Task<List<Tournament>> GetMyTournamentsAsync()
    {
        try
        {
            await AddAuthHeaderAsync();
            return await ExecuteRequestAsync<List<Tournament>>(() => 
                _httpClient.GetAsync("tournaments/my")) ?? new List<Tournament>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении моих турниров");
            return new List<Tournament>();
        }
    }
    
    // Notifications
    public async Task<List<Notification>> GetNotificationsAsync(bool unreadOnly = false)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var queryString = unreadOnly ? "?unreadOnly=true" : "";
            return await ExecuteRequestAsync<List<Notification>>(() => 
                _httpClient.GetAsync($"notifications{queryString}")) ?? new List<Notification>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении уведомлений");
            return new List<Notification>();
        }
    }
    
    public async Task<int> GetUnreadCountAsync()
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var notifications = await GetNotificationsAsync(true);
            return notifications.Count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении количества непрочитанных уведомлений");
            return 0;
        }
    }
    
    public async Task<bool> MarkNotificationAsReadAsync(int notificationId)
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var response = await ExecuteRequestAsync<string>(() => 
                _httpClient.PostAsync($"notifications/{notificationId}/read", null));
            
            return response != null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отметке уведомления как прочитанного {NotificationId}", notificationId);
            return false;
        }
    }
    
    public async Task<bool> MarkAllNotificationsAsReadAsync()
    {
        try
        {
            await AddAuthHeaderAsync();
            
            var response = await ExecuteRequestAsync<string>(() => 
                _httpClient.PostAsync("notifications/read-all", null));
            
            return response != null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отметке всех уведомлений как прочитанных");
            return false;
        }
    }
    
    // Misc
    public async Task<bool> CheckConnectionAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("health");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
    
    public void SetAuthToken(string token)
    {
        _httpClient.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", token);
    }
}

public class ApiResponse<T>
{
    [JsonProperty("success")]
    public bool Success { get; set; }
    
    [JsonProperty("message")]
    public string Message { get; set; } = string.Empty;
    
    [JsonProperty("data")]
    public T? Data { get; set; }
}

public class AuthResponse
{
    [JsonProperty("userId")]
    public int UserId { get; set; }
    
    [JsonProperty("username")]
    public string Username { get; set; } = string.Empty;
    
    [JsonProperty("email")]
    public string Email { get; set; } = string.Empty;
    
    [JsonProperty("fullName")]
    public string FullName { get; set; } = string.Empty;
    
    [JsonProperty("phone")]
    public string Phone { get; set; } = string.Empty;
    
    [JsonProperty("balance")]
    public decimal Balance { get; set; }
    
    [JsonProperty("loyaltyPoints")]
    public int LoyaltyPoints { get; set; }
    
    [JsonProperty("isAdmin")]
    public bool IsAdmin { get; set; }
    
    [JsonProperty("token")]
    public string Token { get; set; } = string.Empty;
}