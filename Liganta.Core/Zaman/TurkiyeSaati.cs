namespace Liganta.Core.Zaman;

public static class TurkiyeSaati
{
    public const string BolgeKimligi = "Europe/Istanbul";

    public const string WindowsBolgeKimligi = "Turkey Standard Time";

    public static TimeZoneInfo Bolge { get; } = BolgeBul();

    public static DateTime SimdiUtc(TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(saat);
        return saat.GetUtcNow().UtcDateTime;
    }

    public static DateTime SimdiYerel(TimeProvider saat) => Yerel(SimdiUtc(saat));

    public static DateOnly Bugun(TimeProvider saat) => DateOnly.FromDateTime(SimdiYerel(saat));

    public static DateTime Yerel(DateTime utc) =>
        utc.Kind == DateTimeKind.Local
            ? TimeZoneInfo.ConvertTime(utc, Bolge)
            : TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Bolge);

    public static DateTime? Yerel(DateTime? utc) => utc is { } deger ? Yerel(deger) : null;

    public static DateOnly Gun(DateTime utc) => DateOnly.FromDateTime(Yerel(utc));

    public static DateTime Utc(DateTime yerel) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(yerel, DateTimeKind.Unspecified), Bolge);

    public static DateTime GunBaslangiciUtc(DateOnly gun) => Utc(gun.ToDateTime(TimeOnly.MinValue));

    private static TimeZoneInfo BolgeBul()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(BolgeKimligi);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(WindowsBolgeKimligi);
        }
    }
}
