namespace Liganta.Tests.Sahteler;

public sealed class ZamanlayiciliSahteSaat : TimeProvider
{
    private readonly Lock _kilit = new();
    private readonly List<SahteZamanlayici> _zamanlayicilar = [];
    private DateTimeOffset _simdi;

    public ZamanlayiciliSahteSaat(DateTime simdi)
    {
        _simdi = new DateTimeOffset(DateTime.SpecifyKind(simdi, DateTimeKind.Utc));
    }

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public int BekleyenZamanlayiciSayisi
    {
        get
        {
            lock (_kilit)
            {
                return _zamanlayicilar.Count(z => z.Bitis is not null);
            }
        }
    }

    public override DateTimeOffset GetUtcNow()
    {
        lock (_kilit)
        {
            return _simdi;
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var zamanlayici = new SahteZamanlayici(this, callback, state);
        zamanlayici.Change(dueTime, period);
        lock (_kilit)
        {
            _zamanlayicilar.Add(zamanlayici);
        }
        return zamanlayici;
    }

    public void Ilerlet(TimeSpan sure)
    {
        List<SahteZamanlayici> vadesiGelenler;
        lock (_kilit)
        {
            _simdi += sure;
            vadesiGelenler = _zamanlayicilar.Where(z => z.Bitis is { } b && b <= _simdi).ToList();
        }
        foreach (var zamanlayici in vadesiGelenler)
        {
            zamanlayici.Tetikle();
        }
    }

    internal DateTimeOffset Simdi => GetUtcNow();

    internal void Kaldir(SahteZamanlayici zamanlayici)
    {
        lock (_kilit)
        {
            _zamanlayicilar.Remove(zamanlayici);
        }
    }

    internal sealed class SahteZamanlayici : ITimer
    {
        private readonly ZamanlayiciliSahteSaat _saat;
        private readonly TimerCallback _geriCagri;
        private readonly object? _durum;
        private TimeSpan _periyot;

        public SahteZamanlayici(ZamanlayiciliSahteSaat saat, TimerCallback geriCagri, object? durum)
        {
            _saat = saat;
            _geriCagri = geriCagri;
            _durum = durum;
        }

        public DateTimeOffset? Bitis { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            _periyot = period;
            Bitis = dueTime == Timeout.InfiniteTimeSpan ? null : _saat.Simdi + dueTime;
            return true;
        }

        public void Tetikle()
        {
            Bitis = _periyot > TimeSpan.Zero && _periyot != Timeout.InfiniteTimeSpan ? _saat.Simdi + _periyot : null;
            _geriCagri(_durum);
        }

        public void Dispose()
        {
            Bitis = null;
            _saat.Kaldir(this);
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
