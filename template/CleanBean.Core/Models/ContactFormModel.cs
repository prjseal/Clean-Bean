using System.ComponentModel.DataAnnotations;

namespace CleanBean.Core.Models;

/// <summary>Binds the Contact page's "Send a message" form (name/email/message).</summary>
public class ContactFormModel
{
    [Required(ErrorMessage = "Enter your name.")]
    [MaxLength(200, ErrorMessage = "Keep your name under 200 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [MaxLength(254, ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Write a message.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Write a message between 10 and 2,000 characters.")]
    public string Message { get; set; } = string.Empty;
}
