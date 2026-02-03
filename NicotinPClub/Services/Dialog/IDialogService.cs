namespace Nicotin.Client.Services.Dialog;

public interface IDialogService
{
    Task ShowLoadingAsync(string message = "Загрузка...");
    Task HideLoadingAsync();
    Task ShowErrorAsync(string message, string title = "Ошибка");
    Task ShowSuccessAsync(string message, string title = "Успех");
    Task ShowInfoAsync(string message, string title = "Информация");
    Task<bool> ShowConfirmationAsync(string message, string title = "Подтверждение");
}

public class DialogService : IDialogService
{
    private readonly INavigationService _navigationService;
    private readonly ILogger<DialogService> _logger;
    private bool _isLoadingVisible;
    
    public DialogService(
        INavigationService navigationService,
        ILogger<DialogService> logger)
    {
        _navigationService = navigationService;
        _logger = logger;
    }
    
    public async Task ShowLoadingAsync(string message = "Загрузка...")
    {
        if (_isLoadingVisible) return;
        
        try
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                // Можно использовать кастомный диалог загрузки
                // Для простоты используем стандартный алерт
                _isLoadingVisible = true;
                _logger.LogDebug("Показан индикатор загрузки: {Message}", message);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка показа индикатора загрузки");
        }
    }
    
    public async Task HideLoadingAsync()
    {
        if (!_isLoadingVisible) return;
        
        try
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                _isLoadingVisible = false;
                _logger.LogDebug("Скрыт индикатор загрузки");
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка скрытия индикатора загрузки");
        }
    }
    
    public async Task ShowErrorAsync(string message, string title = "Ошибка")
    {
        try
        {
            await _navigationService.DisplayAlertAsync(title, message, "OK");
            _logger.LogDebug("Показана ошибка: {Title} - {Message}", title, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка показа ошибки");
        }
    }
    
    public async Task ShowSuccessAsync(string message, string title = "Успех")
    {
        try
        {
            await _navigationService.DisplayAlertAsync(title, message, "OK");
            await _navigationService.DisplaySnackbarAsync(message);
            _logger.LogDebug("Показано успешное сообщение: {Title} - {Message}", title, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка показа успешного сообщения");
        }
    }
    
    public async Task ShowInfoAsync(string message, string title = "Информация")
    {
        try
        {
            await _navigationService.DisplayAlertAsync(title, message, "OK");
            _logger.LogDebug("Показано информационное сообщение: {Title} - {Message}", title, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка показа информационного сообщения");
        }
    }
    
    public async Task<bool> ShowConfirmationAsync(string message, string title = "Подтверждение")
    {
        try
        {
            return await _navigationService.DisplayConfirmationAsync(title, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка показа подтверждения");
            return false;
        }
    }
}