using System.ComponentModel.DataAnnotations;

namespace CleanBean.Membership.Models;

/// <summary>Binds the forgot-password form's single email field.</summary>
public class ForgotPasswordFormModel
{
    [Required(ErrorMessage = "Enter a valid email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;
}
