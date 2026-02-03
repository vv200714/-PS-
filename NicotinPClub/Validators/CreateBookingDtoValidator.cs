using FluentValidation;
using Nicotin.API.DTOs.Bookings;

namespace Nicotin.API.Validators;

public class CreateBookingDtoValidator : AbstractValidator<CreateBookingDto>
{
    public CreateBookingDtoValidator()
    {
        RuleFor(x => x.PcId)
            .GreaterThan(0).WithMessage("Выберите компьютер");
        
        RuleFor(x => x.StartTime)
            .GreaterThan(DateTime.UtcNow.AddMinutes(29))
            .WithMessage("Бронирование должно быть минимум за 30 минут");
        
        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime)
            .WithMessage("Время окончания должно быть позже времени начала");
        
        RuleFor(x => x)
            .Must(x => (x.EndTime - x.StartTime).TotalHours >= 1)
            .WithMessage("Минимальная продолжительность бронирования - 1 час");
        
        RuleFor(x => x)
            .Must(x => (x.EndTime - x.StartTime).TotalHours <= 6)
            .WithMessage("Максимальная продолжительность бронирования - 6 часов");
    }
}