namespace Liganta.Core.Isler;

public sealed class IsHatasiBilgisi : EventArgs
{
    public IsHatasiBilgisi(Exception hata, bool iptalSirasinda)
    {
        Hata = hata ?? throw new ArgumentNullException(nameof(hata));
        IptalSirasinda = iptalSirasinda;
    }

    public Exception Hata { get; }

    public bool IptalSirasinda { get; }
}
