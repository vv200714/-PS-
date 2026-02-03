using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Models;
using Nicotin.Client.Services.Api;
using Nicotin.Client.ViewModels.Base;

namespace Nicotin.Client.ViewModels.Booking;

public partial class MyBookingsViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    
    private List<Booking> _bookings = new();
    private List<Booking> _upcomingBookings = new();
    private List<Booking> _pastBookings = new();
    private List<Booking> _activeBookings = new();
    private string _selectedFilter = "all";
    
    public List<Booking> Bookings
    {
        get => _bookings;
        set
        {
            SetProperty(ref _bookings, value);
            UpdateFilteredLists();
        }
    }
    
    public List<Booking> UpcomingBookings
    {
        get => _upcomingBookings;
        set => SetProperty(ref _upcomingBookings, value);
    }
    
    public List<Booking> PastBookings
    {
        get => _pastBookings;
        set => SetProperty(ref _pastBookings, value);
    }
    
    public List<Booking> ActiveBookings
    {
        get => _activeBookings;
        set => SetProperty(ref _activeBookings, value);
    }
    
    public string SelectedFilter
    {
        get => _selectedFilter;
        set
        {
            SetProperty(ref _selectedFilter, value);
            UpdateFilteredLists();
        }
    }
    
    public MyBookingsViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IApiService apiService,
        ILogger<MyBookingsViewModel> logger)
        : base(navigationService, dialogService, logger)
    {
        _apiService = apiService;
        Title = "Мои бронирования";
    }
    
    protected override async Task InitializeAsync()
    {
        await LoadDataAsync();
        
        // Обновляем каждую минуту для отслеживания активных бронирований
        Device.StartTimer(TimeSpan.FromMinutes(1), () =>
        {
            if (!IsBusy)
                UpdateFilteredLists();
            return true;
        });
    }
    
    protected override async Task LoadDataAsync()
    {
        await ExecuteWithLoading(async () =>
        {
            Bookings = await _apiService.GetUserBookingsAsync();
        });
    }
    
    private void UpdateFilteredLists()
    {
        var now = DateTime.Now;
        
        UpcomingBookings = Bookings
            .Where(b => b.StartTime > now && b.Status == "confirmed")
            .OrderBy(b => b.StartTime)
            .ToList();
            
        ActiveBookings = Bookings
            .Where(b => b.StartTime <= now && b.EndTime > now && b.Status == "confirmed")
            .OrderBy(b => b.StartTime)
            .ToList();
            
        PastBookings = Bookings
            .Where(b => b.EndTime <= now || b.Status == "completed" || b.Status == "cancelled")
            .OrderByDescending(b => b.StartTime)
            .ToList();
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
    private async Task CancelBookingAsync(Booking booking)
    {
        if (!booking.CanCancel)
        {
            await DialogService.ShowErrorAsync("Это бронирование нельзя отменить");
            return;
        }
        
        var reason = await NavigationService.DisplayPromptAsync(
            "Отмена бронирования",
            "Укажите причину отмены:",
            "Отменить",
            "Назад",
            maxLength: 200);
        
        if (!string.IsNullOrEmpty(reason))
        {
            var confirm = await DialogService.ShowConfirmationAsync(
                $"Отменить бронирование на {booking.StartTimeFormatted}?\n" +
                $"Сумма {booking.TotalPriceFormatted} будет возвращена на баланс.",
                "Подтвердить отмену");
            
            if (confirm)
            {
                await ExecuteWithLoading(async () =>
                {
                    var (success, message) = await _apiService.CancelBookingAsync(booking.BookingId, reason);
                    
                    if (success)
                    {
                        await DialogService.ShowSuccessAsync("Бронирование отменено. Средства возвращены на баланс.");
                        await LoadDataAsync();
                    }
                    else
                    {
                        await DialogService.ShowErrorAsync(message);
                    }
                }, "Отмена бронирования...");
            }
        }
    }
    
    [RelayCommand]
    private async Task StartSessionNowAsync(Booking booking)
    {
        if (!booking.IsActive)
        {
            await DialogService.ShowErrorAsync("Бронирование еще не началось или уже закончилось");
            return;
        }
        
        var confirm = await DialogService.ShowConfirmationAsync(
            $"Начать сессию на компьютере {booking.ComputerName} сейчас?",
            "Начать сессию");
        
        if (confirm)
        {
            await ExecuteWithLoading(async () =>
            {
                var (success, message, session) = await _apiService.StartSessionAsync(booking.PcId);
                
                if (success && session != null)
                {
                    await DialogService.ShowSuccessAsync($"Сессия начата на компьютере {booking.ComputerName}");
                    await NavigationService.NavigateToAsync($"//{nameof(Views.Main.DashboardPage)}");
                }
                else
                {
                    await DialogService.ShowErrorAsync(message);
                }
            }, "Запуск сессии...");
        }
    }
    
    [RelayCommand]
    private async Task CreateNewBookingAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Computers.ComputersPage));
    }
    
    [RelayCommand]
    private async Task FilterByStatusAsync(string status)
    {
        SelectedFilter = status;
    }
}