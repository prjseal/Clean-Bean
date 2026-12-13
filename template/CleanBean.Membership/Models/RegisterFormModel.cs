using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace CleanBean.Membership.Models;

/// <summary>
/// Binds the register form's fields; error copy matches auth.js exactly.
/// The password policy is split: config enforces length 8 + digit
/// (Umbraco:CMS:Security:MemberPassword), the regex here adds "at least one
/// letter", which Identity's PasswordOptions can't express.
/// </summary>
public class RegisterFormModel
{
    [Required(ErrorMessage = "Enter your name.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a valid email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password doesn’t meet the requirements below.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).{8,}$", ErrorMessage = "Password doesn’t meet the requirements below.")]
    public string Password { get; set; } = string.Empty;

    // FromForm keeps the markup's hyphenated field name and makes the ModelState
    // key match it, so the view can look errors up by the markup's own name.
    [FromForm(Name = "confirm-password")]
    [Required(ErrorMessage = "Confirm your password.")]
    [Compare(nameof(Password), ErrorMessage = "Passwords don’t match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    // Plain bool: the Razor checkbox renders value="true" so "on" never
    // reaches the binder. Required-ness is checked in the controller to keep
    // the same message as auth.js on the terms field.
    public bool Terms { get; set; }
}
