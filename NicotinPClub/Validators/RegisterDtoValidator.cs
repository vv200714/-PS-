using FluentValidation;
using Nicotin.API.DTOs.Auth;

namespace Nicotin.API.Validators;

public class RegisterDtoValidator : AbstractValidator<RegisterDto>
{
    public RegisterDtoValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Введите имя пользователя")
            .MinimumLength(3).WithMessage("Имя пользователя должно содержать минимум 3 символа")
            .MaximumLength(50).WithMessage("Имя пользователя должно содержать максимум 50 символов")
            .Matches(@"^[a-zA-Z0-9_]+$").WithMessage("Можно использовать только буквы, цифры и нижнее подчеркивание");
        
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Введите email")
            .EmailAddress().WithMessage("Некорректный формат email")
            .MaximumLength(100).WithMessage("Email должен содержать максимум 100 символов");
        
        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Введите телефон")
            .Matches(@"^\+?[1-9]\d{1,14}$").WithMessage("Некорректный формат телефона");
        
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Введите полное имя")
            .MaximumLength(100).WithMessage("Полное имя должно содержать максимум 100 символов");
        
        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Введите пароль")
            .MinimumLength(6).WithMessage("Пароль должен содержать минимум 6 символов");
        
        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password).WithMessage("Пароли не совпадают");
        
        RuleFor(x => x.BirthDate)
            .LessThan(DateTime.Now.AddYears(-14)).WithMessage("Вам должно быть не менее 14 лет")
            .When(x => x.BirthDate.HasValue);
    }
}