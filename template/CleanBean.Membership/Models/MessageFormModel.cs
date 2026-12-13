using System.ComponentModel.DataAnnotations;

namespace CleanBean.Membership.Models;

/// <summary>Binds the Messages page's compose box.</summary>
public class MessageFormModel
{
    [Required(ErrorMessage = "Write a message first.")]
    [MaxLength(2000, ErrorMessage = "Keep messages under 2,000 characters.")]
    public string Message { get; set; } = string.Empty;
}
