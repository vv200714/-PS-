using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Models;
using Nicotin.Client.Services.Api;
using Nicotin.Client.ViewModels.Base;

namespace Nicotin.Client.ViewModels.Auth;

public partial class RegisterViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    
    private string _username = string.Empty;
    private string _email = string.Empty;
    private string _phone = string.Empty;
    private string _fullName = string.Empty;
    private string _password = string.Empty;
    private string _confirmPassword = string.Empty;
    private DateTime _birthDate = DateTime.Now.AddYears(-18);
    private bool _acceptTerms = false;
    
    public string Username
    {
        get => _username;
        set => SetProperty(ref _username, value);
    }
    
    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }
    
    public string Phone
    {
        get => _phone;
        set => SetProperty(ref _phone, value);
    }
    
    public string FullName
    {
        get => _fullName;
        set => SetProperty(ref _fullName, value);
    }
    
    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }
    
    public string ConfirmPassword
    {
        get => _confirmPassword;
        set => SetProperty(ref _confirmPassword, value);
    }
    
    public DateTime BirthDate
    {
        get => _birthDate;
        set => SetProperty(ref _birthDate, value);
    }
    
    public bool AcceptTerms
    {
        get => _acceptTerms;
        set => SetProperty(ref _acceptTerms, value);
    }
    
    public DateTime MinimumDate => DateTime.Now.AddYears(-100);
    public DateTime MaximumDate => DateTime.Now.AddYears(-14);
    
    public RegisterViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IApiService apiService,
        ILogger<RegisterViewModel> logger)
        : base(navigationService, dialogService, logger)
    {
        _apiService = apiService;
        Title = "Регистрация";
    }
    
    [RelayCommand]
    private async Task RegisterAsync()
    {
        if (!ValidateInput())
            return;
        
        await ExecuteWithLoading(async () =>
        {
            var user = new User
            {
                Username = Username,
                Email = Email,
                Phone = Phone,
                FullName = FullName,
                BirthDate = BirthDate
            };
            
            var (success, message, registeredUser) = await _apiService.RegisterAsync(user, Password);
            
            if (success && registeredUser != null)
            {
                await DialogService.ShowSuccessAsync(
                    "Регистрация успешна! Вам начислен бонус 100 рублей на первый заказ.",
                    "Добро пожаловать!");
                    
                await NavigationService.NavigateToAsync($"//{nameof(Views.Main.DashboardPage)}");
            }
            else
            {
                await DialogService.ShowErrorAsync(message);
            }
        }, "Регистрация...");
    }
    
    [RelayCommand]
    private async Task GoToLoginAsync()
    {
        await NavigationService.GoBackAsync();
    }
    
    [RelayCommand]
    private async Task ShowTermsAsync()
    {
        await NavigationService.NavigateToAsync(nameof(Views.Auth.TermsPage));
    }
    
    private bool ValidateInput()
    {
        if (string.IsNullOrWhiteSpace(Username) || Username.Length < 3)
        {
            DialogService.ShowErrorAsync("Имя пользователя должно содержать минимум 3 символа");
            return false;
        }
        
        if (string.IsNullOrWhiteSpace(Email) || !Email.Contains('@'))
        {
            DialogService.ShowErrorAsync("Введите корректный email");
            return false;
        }
        
        if (string.IsNullOrWhiteSpace(Phone) || Phone.Length < 10)
        {
            DialogService.ShowErrorAsync("Введите корректный номер телефона");
            return false;
        }
        
        if (string.IsNullOrWhiteSpace(FullName))
        {
            DialogService.ShowErrorAsync("Введите ваше полное имя");
            return false;
        }
        
        if (string.IsNullOrWhiteSpace(Password) || Password.Length < 6)
        {
            DialogService.ShowErrorAsync("Пароль должен содержать минимум 6 символов");
            return false;
        }
        
        if (Password != ConfirmPassword)
        {
            DialogService.ShowErrorAsync("Пароли не совпадают");
            return false;
        }
        
        if (BirthDate > DateTime.Now.AddYears(-14))
        {
            DialogService.ShowErrorAsync("Вам должно быть не менее 14 лет");
            return false;
        }
        
        if (!AcceptTerms)
        {
            DialogService.ShowErrorAsync("Необходимо принять условия использования");
            return false;
        }
        
        return true;
    }
}