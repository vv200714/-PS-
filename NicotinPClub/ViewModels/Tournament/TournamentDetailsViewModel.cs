using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Models;
using Nicotin.Client.Services.Api;
using Nicotin.Client.ViewModels.Base;

namespace Nicotin.Client.ViewModels.Tournament;

public partial class TournamentDetailsViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    
    private Tournament _tournament = new();
    private List<TournamentParticipant> _participants = new();
    
    public Tournament Tournament
    {
        get => _tournament;
        set => SetProperty(ref _tournament, value);
    }
    
    public List<TournamentParticipant> Participants
    {
        get => _participants;
        set => SetProperty(ref _participants, value);
    }
    
    public TournamentDetailsViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IApiService apiService,
        ILogger<TournamentDetailsViewModel> logger)
        : base(navigationService, dialogService, logger)
    {
        _apiService = apiService;
        Title = "Детали турнира";
    }
    
    public void Initialize(Tournament tournament)
    {
        Tournament = tournament;
        Title = tournament.Name;
        LoadParticipantsAsync();
    }
    
    private async Task LoadParticipantsAsync()
    {
        // В реальном приложении здесь будет загрузка участников турнира
        // Сейчас просто имитируем
        Participants = new List<TournamentParticipant>
        {
            new() { UserName = "Иван Петров", TeamName = "Team Alpha", Status = "checked_in" },
            new() { UserName = "Алексей Сидоров", TeamName = "Team Beta", Status = "checked_in" },
            new() { UserName = "Мария Иванова", TeamName = "Team Gamma", Status = "registered" },
            new() { UserName = "Дмитрий Козлов", TeamName = null, Status = "registered" },
            new() { UserName = "Екатерина Смирнова", TeamName = "Team Delta", Status = "checked_in" }
        };
    }
    
    [RelayCommand]
    private async Task RegisterAsync()
    {
        if (!Tournament.CanRegister)
        {
            if (Tournament.IsFull)
                await DialogService.ShowErrorAsync("Турнир полностью заполнен");
            else if (Tournament.IsRegistered)
                await DialogService.ShowErrorAsync("Вы уже зарегистрированы на этот турнир");
            else
                await DialogService.ShowErrorAsync("Регистрация закрыта");
                
            return;
        }
        
        var teamName = await NavigationService.DisplayPromptAsync(
            "Регистрация на турнир",
            Tournament.EntryFee > 0 ? 
                $"Взнос: {Tournament.EntryFeeFormatted}\nВведите название команды (необязательно):" :
                "Введите название команды (необязательно):",
            "Зарегистрироваться",
            "Отмена",
            maxLength: 50);
        
        if (teamName != null)
        {
            await ExecuteWithLoading(async () =>
            {
                var (success, message) = await _apiService.RegisterForTournamentAsync(
                    Tournament.TournamentId, 
                    string.IsNullOrWhiteSpace(teamName) ? null : teamName);
                
                if (success)
                {
                    await DialogService.ShowSuccessAsync(
                        Tournament.EntryFee > 0 ?
                            $"Вы зарегистрированы на турнир! Взнос {Tournament.EntryFeeFormatted} списан с баланса." :
                            "Вы зарегистрированы на турнир!",
                        "Успешная регистрация");
                    
                    Tournament.IsRegistered = true;
                    await LoadParticipantsAsync();
                }
                else
                {
                    await DialogService.ShowErrorAsync(message);
                }
            }, "Регистрация...");
        }
    }
    
    [RelayCommand]
    private async Task UnregisterAsync()
    {
        var confirm = await DialogService.ShowConfirmationAsync(
            $"Отменить регистрацию на турнир \"{Tournament.Name}\"?\n" +
            (Tournament.EntryFee > 0 ? $"Взнос {Tournament.EntryFeeFormatted} будет возвращен." : ""),
            "Подтвердить отмену");
        
        if (confirm)
        {
            await ExecuteWithLoading(async () =>
            {
                var (success, message) = await _apiService.UnregisterFromTournamentAsync(Tournament.TournamentId);
                
                if (success)
                {
                    await DialogService.ShowSuccessAsync(
                        Tournament.EntryFee > 0 ?
                            "Регистрация отменена. Взнос возвращен на баланс." :
                            "Регистрация отменена.");
                    
                    Tournament.IsRegistered = false;
                    await LoadParticipantsAsync();
                }
                else
                {
                    await DialogService.ShowErrorAsync(message);
                }
            }, "Отмена регистрации...");
        }
    }
    
    [RelayCommand]
    private async Task ViewRulesAsync()
    {
        if (string.IsNullOrEmpty(Tournament.Rules))
        {
            await DialogService.ShowInfoAsync(
                "Правила турнира будут опубликованы ближе к дате начала.",
                "Правила турнира");
        }
        else
        {
            await DialogService.ShowInfoAsync(Tournament.Rules, "Правила турнира");
        }
    }
    
    [RelayCommand]
    private async Task ShareTournamentAsync()
    {
        var shareText = $"Присоединяйся к турниру {Tournament.Name} по {Tournament.GameName} в Nicotin PC Club!\n" +
                       $"Начало: {Tournament.StartDateFormatted}\n" +
                       $"Призовой фонд: {Tournament.PrizePoolFormatted}\n\n" +
                       $"Скачай приложение Nicotin: https://nicotin.club";
        
        // В реальном приложении здесь будет вызов Share API
        await DialogService.ShowInfoAsync(
            "Ссылка на турнир скопирована в буфер обмена",
            "Поделиться");
    }
    
    [RelayCommand]
    private async Task CheckInAsync()
    {
        if (!Tournament.IsRegistered)
        {
            await DialogService.ShowErrorAsync("Вы не зарегистрированы на этот турнир");
            return;
        }
        
        if (DateTime.Now < Tournament.StartDate.AddHours(-1))
        {
            await DialogService.ShowErrorAsync("Чек-ин начнется за 1 час до начала турнира");
            return;
        }
        
        if (DateTime.Now > Tournament.StartDate)
        {
            await DialogService.ShowErrorAsync("Турнир уже начался");
            return;
        }
        
        var confirm = await DialogService.ShowConfirmationAsync(
            "Подтвердить участие в турнире?\n" +
            "После чекин вы не сможете отменить регистрацию.",
            "Подтвердить участие");
        
        if (confirm)
        {
            await ExecuteWithLoading(async () =>
            {
                // В реальном приложении здесь будет вызов API для чекина
                await Task.Delay(1000); // Имитация задержки
                
                await DialogService.ShowSuccessAsync(
                    "Вы успешно зачекинились на турнир!",
                    "Удачи в соревнованиях!");
                
                Tournament.ParticipantStatus = "checked_in";
            }, "Чек-ин...");
        }
    }
}

public class TournamentParticipant
{
    public string UserName { get; set; } = string.Empty;
    public string? TeamName { get; set; }
    public string Status { get; set; } = string.Empty;
}