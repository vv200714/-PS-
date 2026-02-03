namespace Nicotin.Client.Services.Navigation;

public interface INavigationService
{
    Task NavigateToAsync(string route, IDictionary<string, object>? parameters = null);
    Task GoBackAsync();
    Task GoToRootAsync();
    Task<bool> DisplayAlertAsync(string title, string message, string cancel = "OK");
    Task<bool> DisplayConfirmationAsync(string title, string message, string accept = "Да", string cancel = "Нет");
    Task<string?> DisplayPromptAsync(string title, string message, string accept = "OK", string cancel = "Отмена", string placeholder = null);
    Task DisplaySnackbarAsync(string message, int duration = 3000);
}

public class NavigationService : INavigationService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<NavigationService> _logger;
    
    public NavigationService(
        IServiceProvider serviceProvider,
        ILogger<NavigationService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }
    
    public async Task NavigateToAsync(string route, IDictionary<string, object>? parameters = null)
    {
        try
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                if (parameters != null)
                {
                    await Shell.Current.GoToAsync(route, parameters);
                }
                else
                {
                    await Shell.Current.GoToAsync(route);
                }
                
                _logger.LogDebug("Навигация на: {Route}", route);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка навигации на: {Route}", route);
            await DisplayAlertAsync("Ошибка", "Не удалось перейти на страницу");
        }
    }
    
    public async Task GoBackAsync()
    {
        try
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Shell.Current.GoToAsync("..");
                _logger.LogDebug("Навигация назад");
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка навигации назад");
        }
    }
    
    public async Task GoToRootAsync()
    {
        try
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Shell.Current.GoToAsync("//");
                _logger.LogDebug("Навигация на корень");
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка навигации на корень");
        }
    }
    
    public async Task<bool> DisplayAlertAsync(string title, string message, string cancel = "OK")
    {
        try
        {
            return await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Application.Current.MainPage.DisplayAlert(title, message, cancel);
                return true;
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отображения алерта");
            return false;
        }
    }
    
    public async Task<bool> DisplayConfirmationAsync(string title, string message, string accept = "Да", string cancel = "Нет")
    {
        try
        {
            return await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                return await Application.Current.MainPage.DisplayAlert(title, message, accept, cancel);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отображения подтверждения");
            return false;
        }
    }
    
    public async Task<string?> DisplayPromptAsync(string title, string message, string accept = "OK", string cancel = "Отмена", string placeholder = null)
    {
        try
        {
            return await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                return await Application.Current.MainPage.DisplayPromptAsync(title, message, accept, cancel, placeholder);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отображения промпта");
            return null;
        }
    }
    
    public async Task DisplaySnackbarAsync(string message, int duration = 3000)
    {
        try
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                // Используем Community Toolkit Snackbar
                var snackbarOptions = new SnackbarOptions
                {
                    BackgroundColor = Colors.Black,
                    TextColor = Colors.White,
                    CornerRadius = new CornerRadius(8)
                };
                
                Snackbar.Make(
                    message,
                    duration: TimeSpan.FromMilliseconds(duration),
                    visualOptions: snackbarOptions
                ).Show();
                
                _logger.LogDebug("Показан снекбар: {Message}", message);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отображения снекбара");
        }
    }
}