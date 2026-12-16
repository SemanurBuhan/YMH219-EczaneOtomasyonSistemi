namespace Liganta.Tests.Sahteler;

public sealed class SabitSaat : TimeProvider
{
    private readonly DateTimeOffset _simdi;

    public SabitSaat(DateTime simdi)
    {
        _simdi = new DateTimeOffset(DateTime.SpecifyKind(simdi, DateTimeKind.Utc));
    }

    public override DateTimeOffset GetUtcNow() => _simdi;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
