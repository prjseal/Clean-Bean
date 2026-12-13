using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace CleanBean.Core.Extensions;

/// <summary>
/// Renders ModelState into the design's form UI contract: per-field
/// .field__error + aria-invalid/aria-describedby (auth.js's setFieldError
/// shape) and the form-level .auth-form__status line. Lookups are
/// case-insensitive because model properties bind as "Email" while the
/// FromForm-renamed ones bind as their literal markup names.
/// </summary>
public static class FormStateExtensions
{
    private static ModelStateEntry? Entry(ViewDataDictionary viewData, string field)
    {
        foreach (KeyValuePair<string, ModelStateEntry> pair in viewData.ModelState)
        {
            if (string.Equals(pair.Key, field, StringComparison.OrdinalIgnoreCase))
            {
                return pair.Value;
            }
        }

        return null;
    }

    /// <summary>The field's first ModelState error message, or null.</summary>
    public static string? FieldError(this ViewDataDictionary viewData, string field)
    {
        ModelStateEntry? entry = Entry(viewData, field);
        return entry?.Errors.Count > 0 ? entry.Errors[0].ErrorMessage : null;
    }

    /// <summary>The value the user submitted, for repopulating inputs after a failed POST.</summary>
    public static string? AttemptedValue(this ViewDataDictionary viewData, string field)
    {
        return Entry(viewData, field)?.AttemptedValue;
    }

    /// <summary>The first form-level (empty-key) ModelState error, or null.</summary>
    public static string? FormError(this ViewDataDictionary viewData)
    {
        return viewData.FieldError(string.Empty);
    }
}
