using System.ComponentModel.DataAnnotations;

using Microsoft.Extensions.Validation;

namespace giraf_core_v2.DTOs.Users;

#pragma warning disable ASP0029 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
[ValidatableType]
public class RegisterUserRequestDTO
{
    [Required]
    [Length(2, 255)]
    public required string FirstName { get; set; }

    [Required]
    [Length(2, 255)]
    public required string LastName { get; set; }

    [Required]
    [MaxLength(255)]
    [ValidEmail]
    public required string Email { get; set; }

    [Required]
    [Length(3, 255)]
    public required string Username { get; set; }

    [Required]
    [Length(8, 255)]
    public required string Password { get; set; }

    [Required]
    [Length(4, 4)]
    public required EmployeeRole Role { get; set; }
}