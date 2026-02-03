using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Models;
using Nicotin.Client.Services.Api;
using Nicotin.Client.ViewModels.Base;

namespace Nicotin.Client.ViewModels.Booking;

public partial class BookingViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    
    private Computer _computer = new();
    private DateTime _selectedDate = DateTime.Today;
    private TimeSpan _selectedStartTime = new TimeSpan(14, 0, 0);
    private int _durationHours = 2;
    private List<AvailableSlot> _availableSlots = new();
    private decimal _totalPrice;
    
    public Computer Computer
    {
        get => _computer;
        set
        {
            SetProperty(ref _computer, value);
            CalculateTotalPrice();
        }
    }
    
    public DateTime SelectedDate
    {
        get => _selectedDate;
        set
        {
            SetProperty(ref _selectedDate, value);
            LoadAvailableSlotsAsync();
            CalculateTotalPrice();
        }
    }
    
    public TimeSpan SelectedStartTime
    {
        get => _selectedStartTime;
        set
        {
            SetProperty(ref _selectedStartTime, value);
            CalculateTotalPrice();
        }
    }
    
    public int DurationHours
    {
        get => _durationHours;
        set
        {
            SetProperty(ref _durationHours, value);
            CalculateTotalPrice();
        }
    }
    
    public List<AvailableSlot> AvailableSlots
    {
        get => _availableSlots;
        set => SetProperty(ref _availableSlots, value);
    }
    
    public decimal TotalPrice
    {
        get => _totalPrice;
        set => SetProperty(ref _totalPrice, value);
    }
    
    public DateTime SelectedDateTime => SelectedDate.Date + SelectedStartTime;
    public DateTime EndDateTime => SelectedDateTime.AddHours(DurationHours);
    
    public List<int> DurationOptions => new() { 1, 2, 3, 4, 5, 6 };
    public List<TimeSpan> TimeSlots { get; } = GenerateTimeSlots();
    
    public string SelectedDateFormatted => SelectedDate.ToString("dd.MM.yyyy");
    public string SelectedTimeFormatted => SelectedDateTime.ToString("HH:mm");
    public string EndTimeFormatted => EndDateTime.ToString("HH:mm");
    public string TotalPriceFormatted => $"{TotalPrice:N0} ₽";
    
    public BookingViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IApiService apiService,
        ILogger<BookingViewModel> logger)
        : base(navigationService, dialogService, logger)
    {
        _apiService = apiService;
        Title = "Бронирование";
    }
    
    public void Initialize(Computer computer)
    {
        Computer = computer;
        Title = $"Бронирование {computer.Name}";
        LoadAvailableSlotsAsync();
    }
    
    private static List<TimeSpan> GenerateTimeSlots()
    {
        var slots = new List<TimeSpan>();
        for (int hour = 10; hour <= 26; hour++) // 10:00 до 02:00
        {
            slots.Add(new TimeSpan(hour % 24, 0, 0));
        }
        return slots;
    }
    
    private async Task LoadAvailableSlotsAsync()
    {
        await ExecuteWithLoading(async () =>
        {
            AvailableSlots = await _apiService.GetAvailableSlotsAsync(Computer.PcId, SelectedDate);
        }, "Загрузка слотов...");
    }
    
    private void CalculateTotalPrice()
    {
        var basePrice = Computer.HourlyPrice * DurationHours;
        
        // Скидки за продолжительность
        if (DurationHours >= 4) basePrice *= 0.9m; // 10% скидка
        if (DurationHours >= 6) basePrice *= 0.85m; // 15% скидка
        
        TotalPrice = Math.Round(basePrice, 2);
    }
    
    [RelayCommand]
    private async Task SelectPreviousDay()
    {
        SelectedDate = SelectedDate.AddDays(-1);
    }
    
    [RelayCommand]
    private async Task SelectNextDay()
    {
        SelectedDate = SelectedDate.AddDays(1);
    }
    
    [RelayCommand]
    private async Task SelectToday()
    {
        SelectedDate = DateTime.Today;
    }
    
    [RelayCommand]
    private async Task ConfirmBookingAsync()
    {
        // Проверка времени
        if (SelectedDateTime < DateTime.Now.AddMinutes(30))
        {
            await DialogService.ShowErrorAsync("Бронирование должно быть минимум за 30 минут");
            return;
        }
        
        // Проверка доступности
        var isSlotAvailable = AvailableSlots.Any(slot =>
            slot.StartTime <= SelectedDateTime &&
            slot.EndTime >= EndDateTime &&
            slot.IsAvailable);
            
        if (!isSlotAvailable)
        {
            await DialogService.ShowErrorAsync("Выбранное время недоступно");
            return;
        }
        
        var confirmMessage = $"Забронировать компьютер {Computer.Name}?\n\n" +
                            $"📅 Дата: {SelectedDateFormatted}\n" +
                            $"⏰ Время: {SelectedTimeFormatted} - {EndTimeFormatted}\n" +
                            $"⏱️ Продолжительность: {DurationHours} час(а/ов)\n" +
                            $"💰 Стоимость: {TotalPriceFormatted}";
        
        var confirm = await DialogService.ShowConfirmationAsync(confirmMessage, "Подтвердить бронирование");
        
        if (confirm)
        {
            await ExecuteWithLoading(async () =>
            {
                var booking = new Models.Booking
                {
                    PcId = Computer.PcId,
                    StartTime = SelectedDateTime,
                    EndTime = EndDateTime
                };
                
                var (success, message, createdBooking) = await _apiService.CreateBookingAsync(booking);
                
                if (success && createdBooking != null)
                {
                    await DialogService.ShowSuccessAsync(
                        $"Бронирование создано на {SelectedDateFormatted} {SelectedTimeFormatted}",
                        "Успешно!");
                        
                    await NavigationService.NavigateToAsync($"//{nameof(Views.Booking.MyBookingsPage)}");
                }
                else
                {
                    await DialogService.ShowErrorAsync(message);
                }
            }, "Создание бронирования...");
        }
    }
    
    [RelayCommand]
    private async Task AutoSelectBestTime()
    {
        // Находим ближайший доступный слот
        var now = DateTime.Now;
        var todaySlots = AvailableSlots
            .Where(s => s.StartTime.Date == DateTime.Today && s.StartTime > now.AddMinutes(30))
            .OrderBy(s => s.StartTime)
            .FirstOrDefault();
            
        if (todaySlots != null)
        {
            SelectedDate = todaySlots.StartTime.Date;
            SelectedStartTime = todaySlots.StartTime.TimeOfDay;
            await DialogService.ShowSuccessAsync("Найден ближайший доступный слот");
        }
        else
        {
            // Ищем на завтра
            var tomorrow = DateTime.Today.AddDays(1);
            await LoadAvailableSlotsForDateAsync(tomorrow);
            
            var tomorrowSlots = AvailableSlots
                .Where(s => s.StartTime.Date == tomorrow)
                .OrderBy(s => s.StartTime)
                .FirstOrDefault();
                
            if (tomorrowSlots != null)
            {
                SelectedDate = tomorrowSlots.StartTime.Date;
                SelectedStartTime = tomorrowSlots.StartTime.TimeOfDay;
                await DialogService.ShowSuccessAsync("Найден ближайший доступный слот на завтра");
            }
            else
            {
                await DialogService.ShowErrorAsync("Нет доступных слотов на ближайшие дни");
            }
        }
    }
    
    private async Task LoadAvailableSlotsForDateAsync(DateTime date)
    {
        AvailableSlots = await _apiService.GetAvailableSlotsAsync(Computer.PcId, date);
    }
    
    [RelayCommand]
    private async Task ViewComputerDetailsAsync()
    {
        var parameters = new Dictionary<string, object>
        {
            { "Computer", Computer }
        };
        await NavigationService.NavigateToAsync(nameof(Views.Computers.ComputerDetailsPage), parameters);
    }
}
    