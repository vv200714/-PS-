using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Nicotin.Client.Models;

public class User : INotifyPropertyChanged
{
    private int _userId;
    private string _username = string.Empty;
    private string _email = string.Empty;
    private string _fullName = string.Empty;
    private string _phone = string.Empty;
    private decimal _balance;
    private int _loyaltyPoints;
    private bool _isAdmin;
    private string _token = string.Empty;
    
    public int UserId
    {
        get => _userId;
        set => SetProperty(ref _userId, value);
    }
    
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
    
    public string FullName
    {
        get => _fullName;
        set => SetProperty(ref _fullName, value);
    }
    
    public string Phone
    {
        get => _phone;
        set => SetProperty(ref _phone, value);
    }
    
    public decimal Balance
    {
        get => _balance;
        set => SetProperty(ref _balance, value);
    }
    
    public int LoyaltyPoints
    {
        get => _loyaltyPoints;
        set => SetProperty(ref _loyaltyPoints, value);
    }
    
    public bool IsAdmin
    {
        get => _isAdmin;
        set => SetProperty(ref _isAdmin, value);
    }
    
    public string Token
    {
        get => _token;
        set => SetProperty(ref _token, value);
    }
    
    public string BalanceFormatted => $"{Balance:N2} ₽";
    public string LoyaltyPointsFormatted => $"{LoyaltyPoints} баллов";
    
    public event PropertyChangedEventHandler? PropertyChanged;
    
    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
    
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
            
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}