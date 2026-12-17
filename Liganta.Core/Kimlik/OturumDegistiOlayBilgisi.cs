namespace Liganta.Core.Kimlik;

public sealed class OturumDegistiOlayBilgisi : EventArgs
{
    public OturumBilgisi? Onceki { get; }

    public OturumBilgisi? Yeni { get; }

    public bool GirisYapildi => Yeni is not null;

    public OturumDegistiOlayBilgisi(OturumBilgisi? onceki, OturumBilgisi? yeni)
    {
        Onceki = onceki;
        Yeni = yeni;
    }
}
