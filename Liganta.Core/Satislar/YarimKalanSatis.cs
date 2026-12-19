using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Satislar;

public sealed record YarimKalanSatis(
    Guid SatisId,
    string SatisNo,
    Guid KullaniciId,
    int KalemSayisi,
    decimal Toplam,
    decimal OdenenTutar,
    decimal KartlaOdenenTutar,
    DateTime SonIslemZamani,
    bool KutulariBirakildi)
{
    public decimal KalanTutar => Toplam - OdenenTutar;

    public bool OdemeAlindiMi => OdenenTutar > 0;

    public static YarimKalanSatis Olustur(Satis satis)
    {
        ArgumentNullException.ThrowIfNull(satis);
        return new YarimKalanSatis(
            satis.Id,
            satis.SatisNo,
            satis.KullaniciId,
            satis.Kalemler.Count,
            satis.Toplam,
            satis.OdenenTutar,
            satis.KartlaOdenenTutar,
            satis.SonIslemZamani,
            satis.KutulariBirakildiMi);
    }

    public string Ozet()
    {
        var metin = $"{SatisNo} {Para.Metin(Toplam)}";
        if (KartlaOdenenTutar > 0)
        {
            metin += $", kart {Para.Metin(KartlaOdenenTutar)} alındı";
        }
        var digerOdeme = OdenenTutar - KartlaOdenenTutar;
        if (digerOdeme > 0)
        {
            metin += $", {Para.Metin(digerOdeme)} ödeme alındı";
        }
        if (KutulariBirakildi)
        {
            metin += ", karekodlu kutular rafa bırakıldı";
        }
        return metin;
    }

    public string SonIslemMetni => TurkiyeSaati.Yerel(SonIslemZamani).ToString("dd.MM.yyyy HH:mm");

    public static string? UyariMetni(IReadOnlyList<YarimKalanSatis> satislar)
    {
        ArgumentNullException.ThrowIfNull(satislar);
        if (satislar.Count == 0)
        {
            return null;
        }
        var metin = $"{satislar.Count} yarım kalan satış var: {string.Join("; ", satislar.Select(s => s.Ozet()))}. Tamamlayın ya da iptal edin.";
        if (satislar.Any(s => s.KartlaOdenenTutar > 0))
        {
            metin += " Kartla ödeme alınmış satışı iptal etmeden önce POS cihazından iade yapın.";
        }
        if (satislar.Any(s => s.KutulariBirakildi))
        {
            metin += " Rafa bırakılan kutular tamamlarken yeniden ayrılır; bu arada başka satışta kullanıldıysa program ne yapacağınızı söyler.";
        }
        return metin;
    }
}
