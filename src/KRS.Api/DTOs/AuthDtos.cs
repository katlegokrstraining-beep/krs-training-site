using System.ComponentModel.DataAnnotations;

namespace KRS.Api.DTOs;

public class LoginRequestDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class LoginResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public DateTime ExpiresAtUtc { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public IList<string> Roles { get; set; } = [];
}

public class CurrentUserResponseDto
{
    public string UserId { get; set; } = string.Empty;
    public string? Email { get; set; }
    public IList<string> Roles { get; set; } = [];
}
