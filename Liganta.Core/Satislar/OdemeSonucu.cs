using Liganta.Core.DisSistemler;

namespace Liganta.Core.Satislar;

public sealed record OdemeSonucu(
    bool Basarili,
    string Mesaj,
    Odeme? Odeme,
    PosSonucTuru? PosSonucu,
    decimal KalanTutar,
    bool SatisTamamlandi)
{
    public static OdemeSonucu Alindi(Odeme odeme, decimal kalanTutar, bool satisTamamlandi, string mesaj) =>
        new(true, mesaj, odeme, odeme.OdemeTipi == OdemeTipi.Kart ? PosSonucTuru.Onaylandi : null, kalanTutar, satisTamamlandi);

    public static OdemeSonucu PosBasarisiz(PosSonucu pos, decimal kalanTutar) =>
        new(false, pos.Mesaj, null, pos.Tur, kalanTutar, false);
}
