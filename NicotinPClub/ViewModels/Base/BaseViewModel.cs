using System.ComponentModel;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Services.Dialog;
using Nicotin.Client.Services.Navigation;

namespace Nicotin.Client.ViewModels.Base;

public abstract class BaseViewModel : ObservableObject
{
    protected readonly INavigationService NavigationService;
    protected readonly IDialogService DialogService;
    protected readonly ILogger Logger;
    
    private bool _isBusy;
    private string _title = string.Empty;
    
    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }
    
    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }
    
    public IAsyncRelayCommand InitializeCommand { get; protected set; }
    public IAsyncRelayCommand LoadDataCommand { get; protected set; }
    public IAsyncRelayCommand RefreshCommand { get; protected set; }
    
    protected BaseViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        ILogger logger)
    {
        NavigationService = navigationService;
        DialogService = dialogService;
        Logger = logger;
        
        InitializeCommand = new AsyncRelayCommand(InitializeAsync);
        LoadDataCommand = new AsyncRelayCommand(LoadDataAsync);
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
    }
    
    protected virtual Task InitializeAsync() => Task.CompletedTask;
    protected virtual Task LoadDataAsync() => Task.CompletedTask;
    protected virtual Task RefreshAsync() => LoadDataAsync();
    
    protected async Task ExecuteWithLoading(Func<Task> action, string loadingMessage = "Загрузка...")
    {
        if (IsBusy) return;
        
        try
        {
            IsBusy = true;
            await DialogService.ShowLoadingAsync(loadingMessage);
            await action();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Ошибка при выполнении операции");
            await DialogService.ShowErrorAsync(ex.Message);
        }
        finally
        {
            IsBusy = false;
            await DialogService.HideLoadingAsync();
        }
    }
    
    protected async Task<T?> ExecuteWithLoading<T>(Func<Task<T>> action, string loadingMessage = "Загрузка...")
    {
        if (IsBusy) return default;
        
        try
        {
            IsBusy = true;
            await DialogService.ShowLoadingAsync(loadingMessage);
            return await action();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Ошибка при выполнении операции");
            await DialogService.ShowErrorAsync(ex.Message);
            return default;
        }
        finally
        {
            IsBusy = false;
            await DialogService.HideLoadingAsync();
        }
    }
}