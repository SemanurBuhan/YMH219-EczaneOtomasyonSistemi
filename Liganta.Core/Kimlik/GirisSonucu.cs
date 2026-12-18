using Liganta.Core.Zaman;

namespace Liganta.Core.Kimlik;

public sealed record GirisSonucu(bool Basarili, string? HataMesaji, OturumBilgisi? Oturum)
{
    public GirisHataTuru? HataTuru { get; init; }

    public int? KalanDenemeHakki { get; init; }

    public DateTime? KilitBitisZamani { get; init; }

    public int? KalanKilitDakikasi { get; init; }

    public DateTime? KilitBitisYerel => TurkiyeSaati.Yerel(KilitBitisZamani);

    public bool KilitliMi => HataTuru == GirisHataTuru.HesapKilitli;

    public static GirisSonucu Basarisiz(string hataMesaji) => new(false, hataMesaji, null);

    public static GirisSonucu Basarisiz(GirisHataTuru tur, string hataMesaji, int? kalanDenemeHakki = null, DateTime? kilitBitisZamani = null, int? kalanKilitDakikasi = null) =>
        new(false, hataMesaji, null)
        {
            HataTuru = tur,
            KalanDenemeHakki = kalanDenemeHakki,
            KilitBitisZamani = kilitBitisZamani,
            KalanKilitDakikasi = kalanKilitDakikasi
        };

    public static GirisSonucu Basariyla(OturumBilgisi oturum)
    {
        ArgumentNullException.ThrowIfNull(oturum);
        return new GirisSonucu(true, null, oturum);
    }
}
