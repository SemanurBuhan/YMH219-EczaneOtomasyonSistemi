namespace Liganta.Core.DisSistemler.EReceteUretimi;

public sealed class TohumluZar
{
    private ulong _durum;

    public TohumluZar(ulong tohum)
    {
        _durum = tohum;
    }

    public ulong SonrakiSayi()
    {
        _durum += 0x9E3779B97F4A7C15UL;
        var z = _durum;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    public double NextDouble() => (SonrakiSayi() >> 11) * (1.0 / (1UL << 53));

    public int Next(int ustSinir)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ustSinir);
        return (int)(NextDouble() * ustSinir);
    }

    public int Next(int altSinir, int ustSinir)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(altSinir, ustSinir);
        return altSinir + Next(ustSinir - altSinir);
    }
}
