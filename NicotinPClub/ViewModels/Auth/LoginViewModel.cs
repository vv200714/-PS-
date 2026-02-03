using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Models;
using Nicotin.Client.Services.Api;
using Nicotin.Client.Services.Auth;
using Nicotin.Client.ViewModels.Base;

namespace Nicotin.Client.ViewModels.Auth;

public partial class LoginViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    private readonly IAuthService _authService;
    
    private string _username = string.Empty;
    private string _password = string.Empty;
    private bool _rememberMe = true;
    
    public string Username
    {
        get => _username;
        set => SetProperty(ref _username, value);
    }
    
    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }
    
    public bool RememberMe
    {
        get => _rememberMe;
        set => SetProperty(ref _rememberMe, value);
    }
    
    public LoginViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IApiService apiService,
        IAuthService authService,
        ILogger<LoginViewModel> logger)
        : base(navigationService, dialogService, logger)
    {
        _apiService = apiService;
        _authService = authService;
        Title = "Вход в Nicotin";
    }
    
    [RelayCommand]
    private async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Username))
        {
            await DialogService.ShowErrorAsync("Введите логин или email");
            return;
        }
        
        if (string.IsNullOrWhiteSpace(Password))
        {
            await DialogService.ShowErrorAsync("Введите пароль");
            return;
        }
        
        await ExecuteWithLoading(async () =>
        {
            var (success, message, user) = await _apiService.LoginAsync(Username, Password);
            
            if (success && user != null)
            {
                await DialogService.ShowSuccessAsync("Успешный вход!");
                await NavigationService.NavigateToAsync($"//{nameof(Views.Main.DashboardPage)}");
            }
            else
            {
                await DialogService.ShowErrorAsync(message);
            }
        }, "Вход...");
    }
    
    [RelayCommand]
    private async Task GoToRegisterAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Auth.RegisterPage));
    }
    
    [RelayCommand]
    private async Task ForgotPasswordAsync()
    {
        var email = await NavigationService.DisplayPromptAsync(
            "Восстановление пароля",
            "Введите ваш email",
            "Отправить",
            "Отмена",
            "email@example.com");
        
        if (!string.IsNullOrEmpty(email))
        {
            await DialogService.ShowInfoAsync(
                "Инструкции по восстановлению пароля отправлены на указанный email",
                "Проверьте почту");
        }
    }
    
    [RelayCommand]
    private async Task ContinueAsGuestAsync()
    {
        var confirm = await DialogService.ShowConfirmationAsync(
            "В режиме гостя доступен только просмотр компьютеров. " +
            "Для бронирования и заказов необходимо войти в аккаунт.",
            "Продолжить как гость?");
        
        if (confirm)
        {
            await NavigationService.NavigateToAsync($"//{nameof(Views.Computers.ComputersPage)}");
        }
    }
}