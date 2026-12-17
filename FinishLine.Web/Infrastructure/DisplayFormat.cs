using System.Globalization;

namespace FinishLine.Web.Infrastructure;

/// <summary>Formatting helpers for showing API values in the views.</summary>
public static class DisplayFormat
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-ZA");

    /// <summary>1 -> "1st", 2 -> "2nd", 3 -> "3rd", 11 -> "11th", 12 -> "12th", 13 -> "13th", 21 -> "21st", 112 -> "112th".</summary>
    public static string Ordinal(int number)
    {
        // 11, 12 and 13 (and 111, 112, 113...) are always "th"
        var lastTwo = Math.Abs(number) % 100;
        if (lastTwo is 11 or 12 or 13) return $"{number}th";

        return (Math.Abs(number) % 10) switch
        {
            1 => $"{number}st",
            2 => $"{number}nd",
            3 => $"{number}rd",
            _ => $"{number}th"
        };
    }

    /// <summary>Finish time as hh:mm:ss (hours keep counting past 24 for very long races), or a dash.</summary>
    public static string RaceTime(TimeSpan? time) => time is { } t
        ? $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}"
        : "-";

    /// <summary>e.g. "Sat 21 Nov 2026".</summary>
    public static string Date(DateOnly date) => date.ToString("ddd d MMM yyyy", Culture);

    /// <summary>
    /// The API stores enrolment dates in UTC but sends them without a time zone,
    /// so they are marked as UTC here and shown in the server's local time.
    /// </summary>
    public static string LocalDateTime(DateTime utc)
    {
        var local = (utc.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(utc, DateTimeKind.Utc) : utc).ToLocalTime();
        return local.ToString("d MMM yyyy, HH:mm", Culture);
    }

    /// <summary>10.00 -> "10 km", 21.10 -> "21.1 km".</summary>
    public static string Distance(decimal km) => $"{km.ToString("0.##", CultureInfo.InvariantCulture)} km";

    /// <summary>First letters of the first and last name, e.g. "Thabo Mokoena" -> "TM".</summary>
    public static string Initials(string? name)
    {
        var parts = (name ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpperInvariant(),
            _ => (parts[0][..1] + parts[^1][..1]).ToUpperInvariant()
        };
    }

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
}
