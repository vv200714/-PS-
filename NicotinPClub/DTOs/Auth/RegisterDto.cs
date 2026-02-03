using System.ComponentModel.DataAnnotations;

namespace Nicotin.API.DTOs.Auth;

public class RegisterDto
{
    [Required(ErrorMessage = "Введите имя пользователя")]
    [MinLength(3, ErrorMessage = "Имя пользователя должно содержать минимум 3 символа")]
    [MaxLength(50, ErrorMessage = "Имя пользователя должно содержать максимум 50 символов")]
    [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Можно использовать только буквы, цифры и нижнее подчеркивание")]
    public string Username { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Введите email")]
    [EmailAddress(ErrorMessage = "Некорректный формат email")]
    [MaxLength(100, ErrorMessage = "Email должен содержать максимум 100 символов")]
    public string Email { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Введите телефон")]
    [Phone(ErrorMessage = "Некорректный формат телефона")]
    [MaxLength(20, ErrorMessage = "Телефон должен содержать максимум 20 символов")]
    public string Phone { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Введите полное имя")]
    [MaxLength(100, ErrorMessage = "Полное имя должно содержать максимум 100 символов")]
    public string FullName { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Введите пароль")]
    [MinLength(6, ErrorMessage = "Пароль должен содержать минимум 6 символов")]
    public string Password { get; set; } = string.Empty;
    
    [Compare("Password", ErrorMessage = "Пароли не совпадают")]
    public string ConfirmPassword { get; set; } = string.Empty;
    
    public DateTime? BirthDate { get; set; }
}
