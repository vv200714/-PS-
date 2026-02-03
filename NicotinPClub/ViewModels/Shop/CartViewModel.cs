using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Models;
using Nicotin.Client.Services.Api;
using Nicotin.Client.ViewModels.Base;

namespace Nicotin.Client.ViewModels.Shop;

public partial class CartViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    
    private List<Product> _cartItems = new();
    private Computer? _selectedComputer;
    private bool _deliveryToSeat = true;
    private string _notes = string.Empty;
    private decimal _subtotal;
    private decimal _serviceFee = 50; // Сервисный сбор
    private decimal _total;
    
    public List<Product> CartItems
    {
        get => _cartItems;
        set
        {
            SetProperty(ref _cartItems, value);
            CalculateTotals();
        }
    }
    
    public Computer? SelectedComputer
    {
        get => _selectedComputer;
        set
        {
            SetProperty(ref _selectedComputer, value);
            CalculateTotals();
        }
    }
    
    public bool DeliveryToSeat
    {
        get => _deliveryToSeat;
        set => SetProperty(ref _deliveryToSeat, value);
    }
    
    public string Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value);
    }
    
    public decimal Subtotal
    {
        get => _subtotal;
        set => SetProperty(ref _subtotal, value);
    }
    
    public decimal ServiceFee
    {
        get => _serviceFee;
        set
        {
            SetProperty(ref _serviceFee, value);
            CalculateTotals();
        }
    }
    
    public decimal Total
    {
        get => _total;
        set => SetProperty(ref _total, value);
    }
    
    public string SubtotalFormatted => $"{Subtotal:N0} ₽";
    public string ServiceFeeFormatted => $"{ServiceFee:N0} ₽";
    public string TotalFormatted => $"{Total:N0} ₽";
    
    public CartViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IApiService apiService,
        ILogger<CartViewModel> logger)
        : base(navigationService, dialogService, logger)
    {
        _apiService = apiService;
        Title = "Корзина";
    }
    
    public void Initialize(List<Product> cartItems)
    {
        CartItems = cartItems;
        LoadUserComputerAsync();
    }
    
    private async Task LoadUserComputerAsync()
    {
        // В реальном приложении здесь будет получение текущего компьютера пользователя
        // Сейчас просто имитируем
        SelectedComputer = new Computer
        {
            PcId = 1,
            Name = "PC-001",
            Room = "Зал A",
            SeatNumber = 1
        };
    }
    
    private void CalculateTotals()
    {
        Subtotal = CartItems.Sum(item => item.Subtotal);
        Total = Subtotal + (DeliveryToSeat ? ServiceFee : 0);
    }
    
    [RelayCommand]
    private async Task IncreaseQuantityAsync(Product item)
    {
        var cartItem = CartItems.FirstOrDefault(i => i.ProductId == item.ProductId);
        if (cartItem != null)
        {
            cartItem.Quantity++;
            CalculateTotals();
        }
    }
    
    [RelayCommand]
    private async Task DecreaseQuantityAsync(Product item)
    {
        var cartItem = CartItems.FirstOrDefault(i => i.ProductId == item.ProductId);
        if (cartItem != null && cartItem.Quantity > 1)
        {
            cartItem.Quantity--;
            CalculateTotals();
        }
        else if (cartItem != null && cartItem.Quantity == 1)
        {
            await RemoveItemAsync(item);
        }
    }
    
    [RelayCommand]
    private async Task RemoveItemAsync(Product item)
    {
        var cartItem = CartItems.FirstOrDefault(i => i.ProductId == item.ProductId);
        if (cartItem != null)
        {
            var confirm = await DialogService.ShowConfirmationAsync(
                $"Удалить {item.Name} из корзины?",
                "Удаление товара");
            
            if (confirm)
            {
                CartItems.Remove(cartItem);
                CalculateTotals();
                await DialogService.ShowSuccessAsync("Товар удален из корзины");
            }
        }
    }
    
    [RelayCommand]
    private async Task ClearCartAsync()
    {
        if (CartItems.Count == 0) return;
        
        var confirm = await DialogService.ShowConfirmationAsync(
            "Очистить всю корзину?",
            "Очистка корзины");
        
        if (confirm)
        {
            CartItems.Clear();
            CalculateTotals();
            await DialogService.ShowSuccessAsync("Корзина очищена");
        }
    }
    
    [RelayCommand]
    private async Task PlaceOrderAsync()
    {
        if (CartItems.Count == 0)
        {
            await DialogService.ShowErrorAsync("Корзина пуста");
            return;
        }
        
        if (SelectedComputer == null)
        {
            await DialogService.ShowErrorAsync("Выберите компьютер для доставки");
            return;
        }
        
        var orderSummary = $"💻 Компьютер: {SelectedComputer.Name}\n" +
                          $"📍 Место: {SelectedComputer.Room}, место {SelectedComputer.SeatNumber}\n" +
                          $"🚚 Доставка: {(DeliveryToSeat ? "К месту" : "Забрать у стойки")}\n" +
                          $"📝 Заметки: {(string.IsNullOrEmpty(Notes) ? "Нет" : Notes)}\n\n" +
                          $"🛒 Товары:\n{string.Join("\n", CartItems.Select(i => $"  • {i.Name} x{i.Quantity} = {i.SubtotalFormatted}"))}\n\n" +
                          $"💰 Итого: {TotalFormatted}";
        
        var confirm = await DialogService.ShowConfirmationAsync(orderSummary, "Подтвердить заказ");
        
        if (confirm)
        {
            await ExecuteWithLoading(async () =>
            {
                var order = new Order
                {
                    PcId = SelectedComputer.PcId,
                    DeliveryToSeat = DeliveryToSeat,
                    Notes = Notes,
                    Items = CartItems.Select(item => new OrderItem
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        SpecialInstructions = item.SpecialInstructions
                    }).ToList()
                };
                
                var (success, message, createdOrder) = await _apiService.CreateOrderAsync(order);
                
                if (success && createdOrder != null)
                {
                    await DialogService.ShowSuccessAsync(
                        $"Заказ №{createdOrder.OrderId} принят в обработку",
                        "Спасибо за заказ!");
                    
                    // Очищаем корзину
                    CartItems.Clear();
                    CalculateTotals();
                    
                    await NavigationService.NavigateToAsync($"//{nameof(Views.Shop.OrdersPage)}");
                }
                else
                {
                    await DialogService.ShowErrorAsync(message);
                }
            }, "Оформление заказа...");
        }
    }
    
    [RelayCommand]
    private async Task SelectComputerAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Computers.ComputersPage));
    }
    
    [RelayCommand]
    private async Task ContinueShoppingAsync()
    {
        await NavigationService.GoBackAsync();
    }
    
    [RelayCommand]
    private async Task ApplyPromoCodeAsync()
    {
        var promoCode = await NavigationService.DisplayPromptAsync(
            "Промокод",
            "Введите промокод для скидки:",
            "Применить",
            "Отмена");
        
        if (!string.IsNullOrEmpty(promoCode))
        {
            // В реальном приложении здесь будет проверка промокода через API
            if (promoCode.ToUpper() == "NICOTIN10")
            {
                ServiceFee = 0;
                await DialogService.ShowSuccessAsync("Промокод применен! Сервисный сбор отменен.");
            }
            else
            {
                await DialogService.ShowErrorAsync("Промокод недействителен");
            }
        }
    }
}