using System.ComponentModel.DataAnnotations;

namespace KRS.Api.DTOs;

public class AdminUserCreateDto
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    public List<string> Roles { get; set; } = [];

    [Phone]
    [MaxLength(32)]
    public string? PhoneNumber { get; set; }
}

public class AdminUserRolesUpdateDto
{
    [Required]
    [MinLength(1)]
    public List<string> Roles { get; set; } = [];
}

public class AdminUserPasswordResetDto
{
    [Required]
    [MinLength(8)]
    public string NewPassword { get; set; } = string.Empty;
}

public class AdminUserResponseDto
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public IList<string> Roles { get; set; } = [];
    public bool IsActive { get; set; }
    public DateTimeOffset? LockoutEndUtc { get; set; }
    public int AccessFailedCount { get; set; }
}
