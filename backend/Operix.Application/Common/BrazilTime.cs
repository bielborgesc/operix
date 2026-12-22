namespace Operix.Application.Common;

/// <summary>
/// Companies have no time zone setting yet, so documents show times in Brasília time.
/// Dates are stored in UTC.
/// </summary>
public static class BrazilTime
{
    public const string TimeZoneId = "America/Sao_Paulo";
    // Brazil has had no daylight saving time since 2019; used only if the system has no time zone data.
    private static readonly TimeSpan FallbackOffset = TimeSpan.FromHours(-3);

    private static readonly TimeZoneInfo? Zone = FindZone();

    public static DateTime FromUtc(DateTime utc)
    {
        var value = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return Zone is null
            ? DateTime.SpecifyKind(value + FallbackOffset, DateTimeKind.Unspecified)
            : TimeZoneInfo.ConvertTimeFromUtc(value, Zone);
    }

    private static TimeZoneInfo? FindZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return null;
        }
    }
}
