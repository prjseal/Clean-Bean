using System.Globalization;

namespace CleanBean.Core.Extensions;

/// <summary>
/// Shows stored UTC times in the café's own time zone (London), the way the
/// site writes times elsewhere ("Mon 24 Nov, 9:02am").
/// </summary>
public static class CafeTime
{
    private static readonly TimeZoneInfo London = FindLondon();
    private static readonly CultureInfo EnGb = CultureInfo.GetCultureInfo("en-GB");

    public static DateTime ToLondon(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), London);

    public static string Format(DateTime utc)
    {
        DateTime local = ToLondon(utc);
        return local.ToString("ddd d MMM, ", EnGb) + local.ToString("h:mmtt", EnGb).ToLowerInvariant();
    }

    /// <summary>The value for a &lt;time datetime&gt; attribute.</summary>
    public static string Iso(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("o", CultureInfo.InvariantCulture);

    /// <summary>Up to two initials for a message avatar.</summary>
    public static string Initials(string? name)
    {
        var parts = (name ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpperInvariant(),
            _ => (parts[0][..1] + parts[^1][..1]).ToUpperInvariant(),
        };
    }

    // "Europe/London" on Linux and macOS; Windows (the live server) also
    // resolves IANA ids through ICU, which the site ships with.
    private static TimeZoneInfo FindLondon()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/London"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time"); }
    }
}
