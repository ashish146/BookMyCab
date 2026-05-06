using System.ComponentModel.DataAnnotations;

namespace BookMyCab.Web.Models;

public class ContactViewModel
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(60, ErrorMessage = "Email must be at most 60 characters.")]
    public string Email { get; set; } = string.Empty;

    [RegularExpression(@"^\d{10}$", ErrorMessage = "Phone number must be exactly 10 digits."), MaxLength(10)]
    public string? Phone { get; set; }

    [Required, MaxLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Message { get; set; } = string.Empty;
}
