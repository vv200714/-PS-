using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Models;
using Nicotin.Client.Services.Api;
using Nicotin.Client.ViewModels.Base;

namespace Nicotin.Client.ViewModels.Computers;

public partial class ComputerDetailsViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    
    private Computer _computer = new();
    private List<AvailableSlot> _availableSlots = new();
    private DateTime _selectedDate = DateTime.Today;
    
    public Computer Computer
    {
        get => _computer;
        set => SetProperty(ref _computer, value);
    }
    
    public List<AvailableSlot> AvailableSlots
    {
        get => _availableSlots;
        set => SetProperty(ref _availableSlots, value);
    }
    
    public DateTime SelectedDate
    {
        get => _selectedDate;
        set
        {
            SetProperty(ref _selectedDate, value);
            LoadAvailableSlotsAsync();
        }
    }
    
    public string SelectedDateFormatted => SelectedDate.ToString("dd.MM.yyyy");
    
    public ComputerDetailsViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IApiService apiService,
        ILogger<ComputerDetailsViewModel> logger)
        : base(navigationService, dialogService, logger)
    {
        _apiService = apiService;
        Title = "Детали компьютера";
    }
    
    public void Initialize(Computer computer)
    {
        Computer = computer;
        Title = $"Компьютер {computer.Name}";
        LoadAvailableSlotsAsync();
    }
    
    private async Task LoadAvailableSlotsAsync()
    {
        await ExecuteWithLoading(async () =>
        {
            AvailableSlots = await _apiService.GetAvailableSlotsAsync(Computer.PcId, SelectedDate);
        }, "Загрузка слотов...");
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
    private async Task BookSlotAsync(AvailableSlot slot)
    {
        var endTime = slot.StartTime.AddHours((double)slot.DurationHours);
        
        var confirm = await DialogService.ShowConfirmationAsync(
            $"Забронировать компьютер {Computer.Name} с {slot.StartTime:HH:mm} до {endTime:HH:mm}?\n" +
            $"Стоимость: {Computer.HourlyPrice * slot.DurationHours:N0} руб.",
            "Подтвердить бронирование");
        
        if (confirm)
        {
            var booking = new Booking
            {
                PcId = Computer.PcId,
                StartTime = slot.StartTime,
                EndTime = endTime
            };
            
            await ExecuteWithLoading(async () =>
            {
                var (success, message, createdBooking) = await _apiService.CreateBookingAsync(booking);
                
                if (success && createdBooking != null)
                {
                    await DialogService.ShowSuccessAsync(
                        $"Бронирование создано на {slot.StartTime:dd.MM.yyyy HH:mm}",
                        "Успешно!");
                        
                    await NavigationService.GoBackAsync();
                }
                else
                {
                    await DialogService.ShowErrorAsync(message);
                }
            }, "Создание бронирования...");
        }
    }
    
    [RelayCommand]
    private async Task StartSessionAsync()
    {
        if (!Computer.IsAvailable)
        {
            await DialogService.ShowErrorAsync("Этот компьютер сейчас занят");
            return;
        }
        
        var confirm = await DialogService.ShowConfirmationAsync(
            $"Начать сессию на компьютере {Computer.Name}? Стоимость: {Computer.HourlyPriceFormatted}",
            "Начать сессию");
        
        if (confirm)
        {
            await ExecuteWithLoading(async () =>
            {
                var (success, message, session) = await _apiService.StartSessionAsync(Computer.PcId);
                
                if (success && session != null)
                {
                    await DialogService.ShowSuccessAsync(
                        $"Сессия начата на компьютере {Computer.Name}",
                        "Успешно!");
                        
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
    private async Task ViewConfigurationAsync()
    {
        await DialogService.ShowInfoAsync(
            $"💻 Конфигурация: {Computer.Configuration.Name}\n\n" +
            $"⚡ Процессор: {Computer.Configuration.Cpu}\n" +
            $"🎮 Видеокарта: {Computer.Configuration.Gpu}\n" +
            $"🧠 Оперативная память: {Computer.Configuration.RamGb} GB\n" +
            $"💾 Накопитель: {Computer.Configuration.StorageGb} GB\n" +
            $"🖥️ Монитор: {Computer.Configuration.MonitorSize}\n" +
            $"🎧 Периферия: {Computer.Configuration.Peripherals}",
            "Характеристики компьютера");
    }
}