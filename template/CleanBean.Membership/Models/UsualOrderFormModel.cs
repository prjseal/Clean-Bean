using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace CleanBean.Membership.Models;

/// <summary>
/// Binds Tier 0's usual-order form; the two hyphenated checkbox names keep
/// their markup spelling via FromForm renames.
/// </summary>
public class UsualOrderFormModel
{
    public string Drink { get; set; } = string.Empty;

    [MaxLength(30)]
    public string Milk { get; set; } = string.Empty;

    [MaxLength(30)]
    public string Size { get; set; } = string.Empty;

    [FromForm(Name = "extra-shot")]
    public bool ExtraShot { get; set; }

    [FromForm(Name = "add-bake")]
    public bool AddBake { get; set; }

    [MaxLength(500, ErrorMessage = "Keep notes under 500 characters.")]
    public string? Notes { get; set; }
}
