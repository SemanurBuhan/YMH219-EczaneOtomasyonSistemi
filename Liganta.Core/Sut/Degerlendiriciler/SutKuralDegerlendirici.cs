using Liganta.Core.Receteler;

namespace Liganta.Core.Sut.Degerlendiriciler;

public abstract class SutKuralDegerlendirici : ISutKuralDegerlendirici
{
    public abstract SutKuralTipi Tip { get; }

    public KuralBulgusu Degerlendir(SutKurali kural, ReceteKalemi kalem, SutKontrolBaglami baglam)
    {
        ArgumentNullException.ThrowIfNull(kural);
        ArgumentNullException.ThrowIfNull(kalem);
        ArgumentNullException.ThrowIfNull(baglam);
        if (kural.Tip != Tip)
        {
            throw new SutHatasi($"{kural.Kod} kuralı {kural.Tip.Ad()} tipinde; bu değerlendirici {Tip.Ad()} içindir.");
        }
        try
        {
            return Degerlendir(KuralKosulu.Oku(kural.Kosul), kural, kalem, baglam);
        }
        catch (SutHatasi hata)
        {
            return KuralBulgusu.Olustur(kural, KontrolDurumu.KontrolEdilemedi, $"{kural.Kod} kontrol edilemedi: {hata.Message} Kuralı Ayarlar'dan düzeltin; bu ilacı elle kontrol edin.");
        }
    }

    protected abstract KuralBulgusu Degerlendir(KuralKosulu kosul, SutKurali kural, ReceteKalemi kalem, SutKontrolBaglami baglam);

    protected static KuralBulgusu Uygun(SutKurali kural, string gerekce) =>
        KuralBulgusu.Olustur(kural, KontrolDurumu.Uygun, gerekce);

    protected static KuralBulgusu Ihlal(SutKurali kural, string gerekce) =>
        KuralBulgusu.Olustur(kural, kural.Sonuc.Durum(), gerekce);

    protected static KuralBulgusu Edilemedi(SutKurali kural, string gerekce) =>
        KuralBulgusu.Olustur(kural, KontrolDurumu.KontrolEdilemedi, gerekce);

    protected static IEnumerable<GecmisIlac> AyniKapsamdakiGecmis(SutKurali kural, SutKontrolBaglami baglam) =>
        baglam.Gecmis.Where(g => kural.KapsamaGirerMi(g.IlacAdi, g.EtkenMadde, g.AtcKodu, g.ReceteTuru));

    protected static string Tarih(DateOnly tarih) => tarih.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture);

    protected static string Sayi(decimal sayi) => sayi.ToString("#,0.##", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
}
