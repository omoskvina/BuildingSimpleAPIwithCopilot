using System.ComponentModel.DataAnnotations;

namespace UserManagementAPI.DTOs;

public class UpdateUserDto
{
    [Required, StringLength(40, MinimumLength = 3)]
    [RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "Username can only contain letters, numbers, dot, underscore, and hyphen.")]
    public string Username { get; set; } = default!;

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = default!;

    [StringLength(200)]
    public string? FullName { get; set; }

    public bool IsActive { get; set; } = true;
}