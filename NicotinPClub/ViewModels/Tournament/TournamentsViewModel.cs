using CommunityToolkit.Mvvm.Input;
using Nicotin.Client.Models;
using Nicotin.Client.Services.Api;
using Nicotin.Client.ViewModels.Base;

namespace Nicotin.Client.ViewModels.Tournament;

public partial class TournamentsViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    
    private List<Tournament> _tournaments = new();
    private List<Tournament> _upcomingTournaments = new();
    private List<Tournament> _ongoingTournaments = new();
    private List<Tournament> _myTournaments = new();
    private string _selectedFilter = "upcoming";
    private string _searchText = string.Empty;
    
    public List<Tournament> Tournaments
    {
        get => _tournaments;
        set
        {
            SetProperty(ref _tournaments, value);
            UpdateFilteredLists();
        }
    }
    
    public List<Tournament> UpcomingTournaments
    {
        get => _upcomingTournaments;
        set => SetProperty(ref _upcomingTournaments, value);
    }
    
    public List<Tournament> OngoingTournaments
    {
        get => _ongoingTournaments;
        set => SetProperty(ref _ongoingTournaments, value);
    }
    
    public List<Tournament> MyTournaments
    {
        get => _myTournaments;
        set => SetProperty(ref _myTournaments, value);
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
    
    public string SearchText
    {
        get => _searchText;
        set
        {
            SetProperty(ref _searchText, value);
            UpdateFilteredLists();
        }
    }
    
    public TournamentsViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IApiService apiService,
        ILogger<TournamentsViewModel> logger)
        : base(navigationService, dialogService, logger)
    {
        _apiService = apiService;
        Title = "Турниры";
    }
    
    protected override async Task InitializeAsync()
    {
        await LoadDataAsync();
        await LoadMyTournamentsAsync();
    }
    
    protected override async Task LoadDataAsync()
    {
        await ExecuteWithLoading(async () =>
        {
            Tournaments = await _apiService.GetTournamentsAsync();
        });
    }
    
    private async Task LoadMyTournamentsAsync()
    {
        MyTournaments = await _apiService.GetMyTournamentsAsync();
    }
    
    private void UpdateFilteredLists()
    {
        var filtered = Tournaments.AsEnumerable();
        
        // Поиск по названию или игре
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            filtered = filtered.Where(t =>
                t.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                t.GameName.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                t.Description.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
        }
        
        UpcomingTournaments = filtered
            .Where(t => t.Status == "upcoming")
            .OrderBy(t => t.StartDate)
            .ToList();
            
        OngoingTournaments = filtered
            .Where(t => t.Status == "ongoing")
            .OrderBy(t => t.StartDate)
            .ToList();
    }
    
    [RelayCommand]
    private async Task ViewTournamentDetailsAsync(Tournament tournament)
    {
        var parameters = new Dictionary<string, object>
        {
            { "Tournament", tournament }
        };
        await NavigationService.NavigateToAsync(nameof(Views.Tournament.TournamentDetailsPage), parameters);
    }
    
    [RelayCommand]
    private async Task RegisterForTournamentAsync(Tournament tournament)
    {
        if (!tournament.CanRegister)
        {
            if (tournament.IsFull)
                await DialogService.ShowErrorAsync("Турнир полностью заполнен");
            else if (tournament.IsRegistered)
                await DialogService.ShowErrorAsync("Вы уже зарегистрированы на этот турнир");
            else
                await DialogService.ShowErrorAsync("Регистрация закрыта");
                
            return;
        }
        
        var teamName = await NavigationService.DisplayPromptAsync(
            "Регистрация на турнир",
            tournament.EntryFee > 0 ? 
                $"Взнос: {tournament.EntryFeeFormatted}\nВведите название команды (необязательно):" :
                "Введите название команды (необязательно):",
            "Зарегистрироваться",
            "Отмена",
            maxLength: 50);
        
        if (teamName != null) // null если отмена
        {
            await ExecuteWithLoading(async () =>
            {
                var (success, message) = await _apiService.RegisterForTournamentAsync(
                    tournament.TournamentId, 
                    string.IsNullOrWhiteSpace(teamName) ? null : teamName);
                
                if (success)
                {
                    await DialogService.ShowSuccessAsync(
                        tournament.EntryFee > 0 ?
                            $"Вы зарегистрированы на турнир! Взнос {tournament.EntryFeeFormatted} списан с баланса." :
                            "Вы зарегистрированы на турнир!",
                        "Успешная регистрация");
                    
                    await LoadDataAsync();
                    await LoadMyTournamentsAsync();
                }
                else
                {
                    await DialogService.ShowErrorAsync(message);
                }
            }, "Регистрация...");
        }
    }
    
    [RelayCommand]
    private async Task UnregisterFromTournamentAsync(Tournament tournament)
    {
        var confirm = await DialogService.ShowConfirmationAsync(
            $"Отменить регистрацию на турнир \"{tournament.Name}\"?\n" +
            (tournament.EntryFee > 0 ? $"Взнос {tournament.EntryFeeFormatted} будет возвращен." : ""),
            "Подтвердить отмену");
        
        if (confirm)
        {
            await ExecuteWithLoading(async () =>
            {
                var (success, message) = await _apiService.UnregisterFromTournamentAsync(tournament.TournamentId);
                
                if (success)
                {
                    await DialogService.ShowSuccessAsync(
                        tournament.EntryFee > 0 ?
                            "Регистрация отменена. Взнос возвращен на баланс." :
                            "Регистрация отменена.");
                    
                    await LoadDataAsync();
                    await LoadMyTournamentsAsync();
                }
                else
                {
                    await DialogService.ShowErrorAsync(message);
                }
            }, "Отмена регистрации...");
        }
    }
    
    [RelayCommand]
    private async Task RefreshTournamentsAsync()
    {
        await LoadDataAsync();
        await LoadMyTournamentsAsync();
        await DialogService.ShowSuccessAsync("Список турниров обновлен");
    }
    
    [RelayCommand]
    private async Task CreateTournamentAsync()
    {
        await DialogService.ShowInfoAsync(
            "Для создания турнира обратитесь к администратору клуба.",
            "Создание турнира");
    }
    
    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = string.Empty;
    }
}