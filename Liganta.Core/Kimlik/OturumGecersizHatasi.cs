namespace Liganta.Core.Kimlik;

public sealed class OturumGecersizHatasi : Exception
{
    public const string Mesaj = "Hesabınız pasifleştirildi. Eczacınızla görüşün.";

    public OturumGecersizHatasi()
        : base(Mesaj)
    {
    }
}
