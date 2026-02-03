namespace Nicotin.Client.Services.Storage;

public interface IStorageService
{
    Task<T?> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value);
    Task RemoveAsync(string key);
    Task<bool> ContainsKeyAsync(string key);
    Task ClearAsync();
}

public class StorageService : IStorageService
{
    private readonly ILogger<StorageService> _logger;
    
    public StorageService(ILogger<StorageService> logger)
    {
        _logger = logger;
    }
    
    public async Task<T?> GetAsync<T>(string key)
    {
        try
        {
            var json = await SecureStorage.GetAsync(key);
            if (string.IsNullOrEmpty(json))
                return default;
                
            return JsonConvert.DeserializeObject<T>(json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении данных по ключу: {Key}", key);
            return default;
        }
    }
    
    public async Task SetAsync<T>(string key, T value)
    {
        try
        {
            var json = JsonConvert.SerializeObject(value);
            await SecureStorage.SetAsync(key, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при сохранении данных по ключу: {Key}", key);
        }
    }
    
    public async Task RemoveAsync(string key)
    {
        try
        {
            SecureStorage.Remove(key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении данных по ключу: {Key}", key);
        }
    }
    
    public async Task<bool> ContainsKeyAsync(string key)
    {
        try
        {
            var value = await SecureStorage.GetAsync(key);
            return !string.IsNullOrEmpty(value);
        }
        catch
        {
            return false;
        }
    }
    
    public async Task ClearAsync()
    {
        try
        {
            SecureStorage.RemoveAll();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при очистке хранилища");
        }
    }
}