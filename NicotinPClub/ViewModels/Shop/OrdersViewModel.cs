using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Models;
using Nicotin.Client.Services.Api;
using Nicotin.Client.ViewModels.Base;

namespace Nicotin.Client.ViewModels.Shop;

public partial class OrdersViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    
    private List<Order> _orders = new();
    private List<Order> _activeOrders = new();
    private List<Order> _completedOrders = new();
    private string _selectedFilter = "active";
    
    public List<Order> Orders
    {
        get => _orders;
        set
        {
            SetProperty(ref _orders, value);
            UpdateFilteredLists();
        }
    }
    
    public List<Order> ActiveOrders
    {
        get => _activeOrders;
        set => SetProperty(ref _activeOrders, value);
    }
    
    public List<Order> CompletedOrders
    {
        get => _completedOrders;
        set => SetProperty(ref _completedOrders, value);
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
    
    public OrdersViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IApiService apiService,
        ILogger<OrdersViewModel> logger)
        : base(navigationService, dialogService, logger)
    {
        _apiService = apiService;
        Title = "Мои заказы";
    }
    
    protected override async Task InitializeAsync()
    {
        await LoadDataAsync();
        
        // Обновляем каждые 30 секунд для отслеживания статуса заказов
        Device.StartTimer(TimeSpan.FromSeconds(30), () =>
        {
            if (!IsBusy)
                LoadDataAsync();
            return true;
        });
    }
    
    protected override async Task LoadDataAsync()
    {
        await ExecuteWithLoading(async () =>
        {
            Orders = await _apiService.GetUserOrdersAsync();
        });
    }
    
    private void UpdateFilteredLists()
    {
        var activeStatuses = new[] { "pending", "preparing", "ready" };
        var completedStatuses = new[] { "delivered", "cancelled" };
        
        ActiveOrders = Orders
            .Where(o => activeStatuses.Contains(o.Status))
            .OrderByDescending(o => o.CreatedAt)
            .ToList();
            
        CompletedOrders = Orders
            .Where(o => completedStatuses.Contains(o.Status))
            .OrderByDescending(o => o.CreatedAt)
            .ToList();
    }
    
    [RelayCommand]
    private async Task ViewOrderDetailsAsync(Order order)
    {
        var parameters = new Dictionary<string, object>
        {
            { "Order", order }
        };
        await NavigationService.NavigateToAsync(nameof(Views.Shop.OrderDetailsPage), parameters);
    }
    
    [RelayCommand]
    private async Task CancelOrderAsync(Order order)
    {
        if (!order.CanCancel)
        {
            await DialogService.ShowErrorAsync("Этот заказ нельзя отменить");
            return;
        }
        
        var confirm = await DialogService.ShowConfirmationAsync(
            $"Отменить заказ №{order.OrderId}?\n" +
            $"Сумма {order.TotalAmountFormatted} будет возвращена на баланс.",
            "Подтвердить отмену");
        
        if (confirm)
        {
            await ExecuteWithLoading(async () =>
            {
                var (success, message) = await _apiService.CancelOrderAsync(order.OrderId);
                
                if (success)
                {
                    await DialogService.ShowSuccessAsync("Заказ отменен. Средства возвращены на баланс.");
                    await LoadDataAsync();
                }
                else
                {
                    await DialogService.ShowErrorAsync(message);
                }
            }, "Отмена заказа...");
        }
    }
    
    [RelayCommand]
    private async Task TrackOrderAsync(Order order)
    {
        var statusMessage = order.Status switch
        {
            "pending" => "⏳ Заказ принят, ожидает начала приготовления",
            "preparing" => "👨‍🍳 Заказ готовится, примерное время: 15-20 минут",
            "ready" => "✅ Заказ готов к выдаче",
            "delivered" => "🚚 Заказ доставлен на место",
            "cancelled" => "❌ Заказ отменен",
            _ => "ℹ️ Статус заказа: " + order.Status
        };
        
        await DialogService.ShowInfoAsync(
            $"📦 Заказ №{order.OrderId}\n\n" +
            $"{statusMessage}\n\n" +
            $"💻 Компьютер: {order.ComputerName}\n" +
            $"📍 Место: {order.Room}, место {order.SeatNumber}\n" +
            $"🕐 Создан: {order.CreatedAtFormatted}\n" +
            $"💰 Сумма: {order.TotalAmountFormatted}",
            "Статус заказа");
    }
    
    [RelayCommand]
    private async Task RepeatOrderAsync(Order order)
    {
        var confirm = await DialogService.ShowConfirmationAsync(
            $"Повторить заказ №{order.OrderId}?\n" +
            $"Товары будут добавлены в корзину.",
            "Повторить заказ");
        
        if (confirm)
        {
            // В реальном приложении здесь будет добавление товаров в корзину
            await DialogService.ShowSuccessAsync("Товары добавлены в корзину");
            await NavigationService.NavigateToAsync(nameof(Views.Shop.ProductsPage));
        }
    }
    
    [RelayCommand]
    private async Task CreateNewOrderAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Shop.ProductsPage));
    }
    
    [RelayCommand]
    private async Task FilterByStatusAsync(string status)
    {
        SelectedFilter = status;
    }
}