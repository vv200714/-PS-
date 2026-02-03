using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Models;
using Nicotin.Client.Services.Api;
using Nicotin.Client.ViewModels.Base;

namespace Nicotin.Client.ViewModels.Computers;

public partial class ComputersViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    
    private List<Computer> _computers = new();
    private List<string> _rooms = new();
    private List<PcConfiguration> _configurations = new();
    private List<Computer> _filteredComputers = new();
    
    private string _selectedRoom = "Все";
    private int? _selectedConfigId;
    private string _searchText = string.Empty;
    private Computer? _selectedComputer;
    
    public List<Computer> Computers
    {
        get => _computers;
        set
        {
            SetProperty(ref _computers, value);
            ApplyFilters();
        }
    }
    
    public List<string> Rooms
    {
        get => _rooms;
        set => SetProperty(ref _rooms, value);
    }
    
    public List<PcConfiguration> Configurations
    {
        get => _configurations;
        set => SetProperty(ref _configurations, value);
    }
    
    public List<Computer> FilteredComputers
    {
        get => _filteredComputers;
        set => SetProperty(ref _filteredComputers, value);
    }
    
    public string SelectedRoom
    {
        get => _selectedRoom;
        set
        {
            SetProperty(ref _selectedRoom, value);
            ApplyFilters();
        }
    }
    
    public int? SelectedConfigId
    {
        get => _selectedConfigId;
        set
        {
            SetProperty(ref _selectedConfigId, value);
            ApplyFilters();
        }
    }
    
    public string SearchText
    {
        get => _searchText;
        set
        {
            SetProperty(ref _searchText, value);
            ApplyFilters();
        }
    }
    
    public Computer? SelectedComputer
    {
        get => _selectedComputer;
        set
        {
            SetProperty(ref _selectedComputer, value);
            if (value != null)
                ViewComputerDetailsAsync(value);
        }
    }
    
    public ComputersViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IApiService apiService,
        ILogger<ComputersViewModel> logger)
        : base(navigationService, dialogService, logger)
    {
        _apiService = apiService;
        Title = "Компьютеры";
    }
    
    protected override async Task InitializeAsync()
    {
        await LoadFiltersAsync();
        await LoadDataAsync();
    }
    
    protected override async Task LoadDataAsync()
    {
        await ExecuteWithLoading(async () =>
        {
            Computers = await _apiService.GetComputersAsync();
        });
    }
    
    private async Task LoadFiltersAsync()
    {
        Rooms = await _apiService.GetRoomsAsync();
        Rooms.Insert(0, "Все");
        
        Configurations = await _apiService.GetConfigurationsAsync();
    }
    
    private void ApplyFilters()
    {
        if (Computers == null) return;
        
        var filtered = Computers.AsEnumerable();
        
        // Фильтр по комнате
        if (SelectedRoom != "Все")
        {
            filtered = filtered.Where(c => c.Room == SelectedRoom);
        }
        
        // Фильтр по конфигурации
        if (SelectedConfigId.HasValue)
        {
            filtered = filtered.Where(c => c.Configuration.ConfigId == SelectedConfigId.Value);
        }
        
        // Поиск по названию
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            filtered = filtered.Where(c =>
                c.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                c.Configuration.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
        }
        
        FilteredComputers = filtered.ToList();
    }
    
    [RelayCommand]
    private async Task RefreshComputersAsync()
    {
        await LoadDataAsync();
        await DialogService.ShowSuccessAsync("Список обновлен");
    }
    
    [RelayCommand]
    private async Task ViewComputerDetailsAsync(Computer computer)
    {
        var parameters = new Dictionary<string, object>
        {
            { "Computer", computer }
        };
        await NavigationService.NavigateToAsync(nameof(Views.Computers.ComputerDetailsPage), parameters);
    }
    
    [RelayCommand]
    private async Task BookComputerAsync(Computer computer)
    {
        var parameters = new Dictionary<string, object>
        {
            { "Computer", computer }
        };
        await NavigationService.NavigateToAsync(nameof(Views.Booking.BookingPage), parameters);
    }
    
    [RelayCommand]
    private async Task StartSessionAsync(Computer computer)
    {
        if (!computer.IsAvailable)
        {
            await DialogService.ShowErrorAsync("Этот компьютер сейчас занят");
            return;
        }
        
        var confirm = await DialogService.ShowConfirmationAsync(
            $"Начать сессию на компьютере {computer.Name}? Стоимость: {computer.HourlyPriceFormatted}",
            "Начать сессию");
        
        if (confirm)
        {
            await ExecuteWithLoading(async () =>
            {
                var (success, message, session) = await _apiService.StartSessionAsync(computer.PcId);
                
                if (success && session != null)
                {
                    await DialogService.ShowSuccessAsync(
                        $"Сессия начата на компьютере {computer.Name}",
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
    private void ClearFilters()
    {
        SelectedRoom = "Все";
        SelectedConfigId = null;
        SearchText = string.Empty;
    }
}