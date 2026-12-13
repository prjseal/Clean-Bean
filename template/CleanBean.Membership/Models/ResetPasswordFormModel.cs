using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace CleanBean.Membership.Models;

/// <summary>
/// Binds the reset-password form: the new password pair plus the hidden
/// email/token carried over from the emailed reset link's query string.
/// Email/token emptiness is checked in the controller (form-level
/// invalid-link error), not by Required attributes — a missing token is a
/// broken link, not a field the user can fix.
/// </summary>
public class ResetPasswordFormModel
{
    public string Email { get; set; } = string.Empty;

    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password doesn’t meet the requirements below.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).{8,}$", ErrorMessage = "Password doesn’t meet the requirements below.")]
    public string Password { get; set; } = string.Empty;

    [FromForm(Name = "confirm-password")]
    [Required(ErrorMessage = "Confirm your password.")]
    [Compare(nameof(Password), ErrorMessage = "Passwords don’t match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
