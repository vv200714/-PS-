namespace Nicotin.API.DTOs.Auth;

public class AuthResponse
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public int LoyaltyPoints { get; set; }
    public bool IsAdmin { get; set; }
    public string Token { get; set; } = string.Empty;
}