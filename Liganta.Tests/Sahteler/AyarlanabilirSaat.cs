namespace Liganta.Tests.Sahteler;

public sealed class AyarlanabilirSaat : TimeProvider
{
    private DateTimeOffset _simdi;

    public AyarlanabilirSaat(DateTime simdi)
    {
        _simdi = new DateTimeOffset(DateTime.SpecifyKind(simdi, DateTimeKind.Utc));
    }

    public void Ilerlet(TimeSpan sure) => _simdi += sure;

    public override DateTimeOffset GetUtcNow() => _simdi;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
