using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Nicotin.Client.Models;

public class Booking : INotifyPropertyChanged
{
    private int _bookingId;
    private int _pcId;
    private string _computerName = string.Empty;
    private string _room = string.Empty;
    private int _seatNumber;
    private DateTime _startTime;
    private DateTime _endTime;
    private decimal _totalHours;
    private decimal _totalPrice;
    private string _status = string.Empty;
    private string _paymentStatus = string.Empty;
    private DateTime _createdAt;
    private bool _canCancel;
    
    public int BookingId
    {
        get => _bookingId;
        set => SetProperty(ref _bookingId, value);
    }
    
    public int PcId
    {
        get => _pcId;
        set => SetProperty(ref _pcId, value);
    }
    
    public string ComputerName
    {
        get => _computerName;
        set => SetProperty(ref _computerName, value);
    }
    
    public string Room
    {
        get => _room;
        set => SetProperty(ref _room, value);
    }
    
    public int SeatNumber
    {
        get => _seatNumber;
        set => SetProperty(ref _seatNumber, value);
    }
    
    public DateTime StartTime
    {
        get => _startTime;
        set => SetProperty(ref _startTime, value);
    }
    
    public DateTime EndTime
    {
        get => _endTime;
        set => SetProperty(ref _endTime, value);
    }
    
    public decimal TotalHours
    {
        get => _totalHours;
        set => SetProperty(ref _totalHours, value);
    }
    
    public decimal TotalPrice
    {
        get => _totalPrice;
        set => SetProperty(ref _totalPrice, value);
    }
    
    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }
    
    public string PaymentStatus
    {
        get => _paymentStatus;
        set => SetProperty(ref _paymentStatus, value);
    }
    
    public DateTime CreatedAt
    {
        get => _createdAt;
        set => SetProperty(ref _createdAt, value);
    }
    
    public bool CanCancel
    {
        get => _canCancel;
        set => SetProperty(ref _canCancel, value);
    }
    
    // Форматированные свойства
    public string StartTimeFormatted => StartTime.ToString("dd.MM.yyyy HH:mm");
    public string EndTimeFormatted => EndTime.ToString("HH:mm");
    public string DurationFormatted => $"{TotalHours:F1} часа";
    public string TotalPriceFormatted => $"{TotalPrice:N0} ₽";
    
    public string StatusColor => Status switch
    {
        "confirmed" => "#4CAF50",    // Green
        "pending" => "#FF9800",      // Orange
        "cancelled" => "#F44336",    // Red
        "completed" => "#2196F3",    // Blue
        _ => "#9E9E9E"
    };
    
    public string StatusText => Status switch
    {
        "confirmed" => "Подтверждено",
        "pending" => "Ожидание",
        "cancelled" => "Отменено",
        "completed" => "Завершено",
        _ => Status
    };
    
    public bool IsUpcoming => Status == "confirmed" && StartTime > DateTime.Now;
    public bool IsActive => Status == "confirmed" && StartTime <= DateTime.Now && EndTime > DateTime.Now;
    public bool IsPast => Status == "completed" || EndTime <= DateTime.Now;
    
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
