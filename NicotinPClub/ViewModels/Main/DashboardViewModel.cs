using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Models;
using Nicotin.Client.Services.Api;
using Nicotin.Client.Services.Auth;
using Nicotin.Client.ViewModels.Base;

namespace Nicotin.Client.ViewModels.Main;

public partial class DashboardViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    private readonly IAuthService _authService;
    
    private User _currentUser = new();
    private List<Booking> _upcomingBookings = new();
    private List<Notification> _notifications = new();
    private int _unreadNotificationsCount;
    private bool _hasActiveSession;
    private GamingSession? _activeSession;
    
    public User CurrentUser
    {
        get => _currentUser;
        set => SetProperty(ref _currentUser, value);
    }
    
    public List<Booking> UpcomingBookings
    {
        get => _upcomingBookings;
        set => SetProperty(ref _upcomingBookings, value);
    }
    
    public List<Notification> Notifications
    {
        get => _notifications;
        set => SetProperty(ref _notifications, value);
    }
    
    public int UnreadNotificationsCount
    {
        get => _unreadNotificationsCount;
        set => SetProperty(ref _unreadNotificationsCount, value);
    }
    
    public bool HasActiveSession
    {
        get => _hasActiveSession;
        set => SetProperty(ref _hasActiveSession, value);
    }
    
    public GamingSession? ActiveSession
    {
        get => _activeSession;
        set => SetProperty(ref _activeSession, value);
    }
    
    public string WelcomeMessage => $"Добро пожаловать, {CurrentUser.FullName}!";
    public string NextBookingText => UpcomingBookings.Any() ? 
        $"Следующее бронирование: {UpcomingBookings.First().ComputerName}" : 
        "У вас нет предстоящих бронирований";
    
    public DashboardViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IApiService apiService,
        IAuthService authService,
        ILogger<DashboardViewModel> logger)
        : base(navigationService, dialogService, logger)
    {
        _apiService = apiService;
        _authService = authService;
        Title = "Главная";
    }
    
    protected override async Task InitializeAsync()
    {
        await LoadUserDataAsync();
        await LoadDashboardDataAsync();
        
        // Обновляем данные каждые 30 секунд
        Device.StartTimer(TimeSpan.FromSeconds(30), () =>
        {
            if (!IsBusy)
                LoadDashboardDataAsync();
            return true;
        });
    }
    
    protected override async Task LoadDataAsync()
    {
        await LoadDashboardDataAsync();
    }
    
    private async Task LoadUserDataAsync()
    {
        var user = await _authService.GetUserAsync();
        if (user != null)
        {
            CurrentUser = user;
        }
        
        // Обновляем данные пользователя с сервера
        var updatedUser = await _apiService.GetUserProfileAsync();
        if (updatedUser != null)
        {
            CurrentUser = updatedUser;
            await _authService.SaveUserAsync(updatedUser);
        }
    }
    
    private async Task LoadDashboardDataAsync()
    {
        await ExecuteWithLoading(async () =>
        {
            // Загружаем предстоящие бронирования
            var bookings = await _apiService.GetUserBookingsAsync("confirmed");
            UpcomingBookings = bookings
                .Where(b => b.StartTime > DateTime.Now)
                .OrderBy(b => b.StartTime)
                .Take(3)
                .ToList();
            
            // Загружаем уведомления
            Notifications = await _apiService.GetNotificationsAsync(true);
            UnreadNotificationsCount = Notifications.Count;
            
            // Проверяем активную сессию
            await CheckActiveSessionAsync();
        });
    }
    
    private async Task CheckActiveSessionAsync()
    {
        // В реальном приложении здесь будет проверка активной сессии
        // Пока просто имитируем
        HasActiveSession = false;
    }
    
    [RelayCommand]
    private async Task GoToComputersAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Computers.ComputersPage));
    }
    
    [RelayCommand]
    private async Task GoToBookingsAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Booking.MyBookingsPage));
    }
    
    [RelayCommand]
    private async Task GoToOrdersAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Shop.OrdersPage));
    }
    
    [RelayCommand]
    private async Task GoToProfileAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Main.ProfilePage));
    }
    
    [RelayCommand]
    private async Task GoToNotificationsAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Main.NotificationsPage));
    }
    
    [RelayCommand]
    private async Task StartQuickSessionAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Computers.ComputersPage));
    }
    
    [RelayCommand]
    private async Task MakeQuickOrderAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Shop.ProductsPage));
    }
    
    [RelayCommand]
    private async Task ViewBookingDetailsAsync(Booking booking)
    {
        var parameters = new Dictionary<string, object>
        {
            { "Booking", booking }
        };
        await NavigationService.NavigateToAsync(nameof(Views.Booking.BookingDetailsPage), parameters);
    }
    
    [RelayCommand]
    private async Task ViewNotificationDetailsAsync(Notification notification)
    {
        await _apiService.MarkNotificationAsReadAsync(notification.NotificationId);
        
        if (notification.RelatedId.HasValue)
        {
            switch (notification.Type)
            {
                case "booking":
                    var booking = await _apiService.GetBookingAsync(notification.RelatedId.Value);
                    if (booking != null)
                    {
                        var parameters = new Dictionary<string, object> { { "Booking", booking } };
                        await NavigationService.NavigateToAsync(nameof(Views.Booking.BookingDetailsPage), parameters);
                    }
                    break;
                    
                case "order":
                    var order = await _apiService.GetOrderAsync(notification.RelatedId.Value);
                    if (order != null)
                    {
                        var parameters = new Dictionary<string, object> { { "Order", order } };
                        await NavigationService.NavigateToAsync(nameof(Views.Shop.OrderDetailsPage), parameters);
                    }
                    break;
                    
                case "tournament":
                    var tournament = await _apiService.GetTournamentAsync(notification.RelatedId.Value);
                    if (tournament != null)
                    {
                        var parameters = new Dictionary<string, object> { { "Tournament", tournament } };
                        await NavigationService.NavigateToAsync(nameof(Views.Tournament.TournamentDetailsPage), parameters);
                    }
                    break;
            }
        }
        
        await LoadDataAsync();
    }
}
