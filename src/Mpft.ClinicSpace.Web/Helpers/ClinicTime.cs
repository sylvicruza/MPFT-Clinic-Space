using System.Globalization;

namespace Mpft.ClinicSpace.Web.Helpers;

public static class ClinicTime
{
    private static readonly TimeZoneInfo UkTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");
    private static readonly CultureInfo UkCulture = CultureInfo.GetCultureInfo("en-GB");

    public static DateTime? ToUtc(DateTime local)
    {
        // The form submits a UK wall-clock time without an offset. Clock changes can make it ambiguous.
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (UkTimeZone.IsInvalidTime(local) || UkTimeZone.IsAmbiguousTime(local))
            return null;

        return TimeZoneInfo.ConvertTimeToUtc(local, UkTimeZone);
    }

    public static string Display(DateTime utc)
    {
        // SQLite materializes timestamps without a DateTimeKind. The stored values are UTC.
        utc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, UkTimeZone);
        var zone = UkTimeZone.IsDaylightSavingTime(utc) ? "BST" : "GMT";
        return $"{local.ToString("d MMM yyyy, HH:mm", UkCulture)} {zone}";
    }

    public static string IsoUtc(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture);
}
