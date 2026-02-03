using System.ComponentModel.DataAnnotations;

namespace Nicotin.API.DTOs.Auth;

public class LoginDto
{
    [Required(ErrorMessage = "Введите логин или email")]
    public string Username { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Введите пароль")]
    [MinLength(6, ErrorMessage = "Пароль должен содержать минимум 6 символов")]
    public string Password { get; set; } = string.Empty;
}
