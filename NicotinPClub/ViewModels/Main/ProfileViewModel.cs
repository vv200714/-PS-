using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Models;
using Nicotin.Client.Services.Api;
using Nicotin.Client.Services.Auth;
using Nicotin.Client.ViewModels.Base;

namespace Nicotin.Client.ViewModels.Main;

public partial class ProfileViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    private readonly IAuthService _authService;
    
    private User _currentUser = new();
    private TransactionSummary? _transactionSummary;
    private List<Transaction> _recentTransactions = new();
    
    public User CurrentUser
    {
        get => _currentUser;
        set => SetProperty(ref _currentUser, value);
    }
    
    public TransactionSummary? TransactionSummary
    {
        get => _transactionSummary;
        set => SetProperty(ref _transactionSummary, value);
    }
    
    public List<Transaction> RecentTransactions
    {
        get => _recentTransactions;
        set => SetProperty(ref _recentTransactions, value);
    }
    
    public ProfileViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IApiService apiService,
        IAuthService authService,
        ILogger<ProfileViewModel> logger)
        : base(navigationService, dialogService, logger)
    {
        _apiService = apiService;
        _authService = authService;
        Title = "Профиль";
    }
    
    protected override async Task InitializeAsync()
    {
        await LoadUserDataAsync();
    }
    
    protected override async Task LoadDataAsync()
    {
        await ExecuteWithLoading(async () =>
        {
            await LoadUserDataAsync();
            await LoadTransactionDataAsync();
        });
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
    
    private async Task LoadTransactionDataAsync()
    {
        TransactionSummary = await _apiService.GetTransactionSummaryAsync();
        RecentTransactions = await _apiService.GetTransactionsAsync(pageSize: 5);
    }
    
    [RelayCommand]
    private async Task EditProfileAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Main.EditProfilePage));
    }
    
    [RelayCommand]
    private async Task DepositAsync()
    {
        var amountStr = await NavigationService.DisplayPromptAsync(
            "Пополнение баланса",
            "Введите сумму (от 100 до 50 000 руб.)",
            "Пополнить",
            "Отмена",
            "1000",
            keyboard: Keyboard.Numeric);
        
        if (!string.IsNullOrEmpty(amountStr) && decimal.TryParse(amountStr, out var amount))
        {
            if (amount < 100 || amount > 50000)
            {
                await DialogService.ShowErrorAsync("Сумма должна быть от 100 до 50 000 руб.");
                return;
            }
            
            var paymentMethod = await ShowPaymentMethodSelectionAsync();
            if (!string.IsNullOrEmpty(paymentMethod))
            {
                await ExecuteWithLoading(async () =>
                {
                    var (success, message, transaction) = await _apiService.DepositAsync(amount, paymentMethod);
                    
                    if (success)
                    {
                        await DialogService.ShowSuccessAsync($"Баланс пополнен на {amount:N0} руб.");
                        await LoadDataAsync();
                    }
                    else
                    {
                        await DialogService.ShowErrorAsync(message);
                    }
                }, "Пополнение...");
            }
        }
    }
    
    [RelayCommand]
    private async Task ViewTransactionsAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Main.TransactionsPage));
    }
    
    [RelayCommand]
    private async Task ChangePasswordAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Auth.ChangePasswordPage));
    }
    
    [RelayCommand]
    private async Task LogoutAsync()
    {
        var confirm = await DialogService.ShowConfirmationAsync(
            "Вы действительно хотите выйти из аккаунта?",
            "Выход");
        
        if (confirm)
        {
            await ExecuteWithLoading(async () =>
            {
                await _apiService.LogoutAsync();
                await NavigationService.NavigateToAsync($"//{nameof(Views.Auth.LoginPage)}");
            }, "Выход...");
        }
    }
    
    [RelayCommand]
    private async Task ContactSupportAsync()
    {
        var message = await NavigationService.DisplayPromptAsync(
            "Обращение в поддержку",
            "Опишите вашу проблему или вопрос:",
            "Отправить",
            "Отмена",
            maxLength: 500);
        
        if (!string.IsNullOrEmpty(message))
        {
            await DialogService.ShowSuccessAsync(
                "Ваше обращение отправлено. Мы ответим вам в течение 24 часов.",
                "Спасибо за обращение!");
        }
    }
    
    private async Task<string?> ShowPaymentMethodSelectionAsync()
    {
        var result = await Application.Current.MainPage.DisplayActionSheet(
            "Выберите способ оплаты",
            "Отмена",
            null,
            "💳 Банковская карта",
            "📱 Мобильный платеж",
            "💵 Наличные в клубе");
        
        return result switch
        {
            "💳 Банковская карта" => "card",
            "📱 Мобильный платеж" => "mobile",
            "💵 Наличные в клубе" => "cash",
            _ => null
        };
    }
}