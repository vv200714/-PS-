using System.ComponentModel.DataAnnotations;

namespace Nicotin.API.DTOs.Bookings;

public class CreateBookingDto
{
    [Required(ErrorMessage = "Выберите компьютер")]
    public int PcId { get; set; }
    
    [Required(ErrorMessage = "Укажите время начала")]
    public DateTime StartTime { get; set; }
    
    [Required(ErrorMessage = "Укажите время окончания")]
    public DateTime EndTime { get; set; }
}