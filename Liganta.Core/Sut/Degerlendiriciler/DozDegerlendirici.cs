using Liganta.Core.Receteler;

namespace Liganta.Core.Sut.Degerlendiriciler;

public sealed class DozDegerlendirici : SutKuralDegerlendirici
{
    public override SutKuralTipi Tip => SutKuralTipi.Doz;

    protected override KuralBulgusu Degerlendir(KuralKosulu kosul, SutKurali kural, ReceteKalemi kalem, SutKontrolBaglami baglam)
    {
        var sinir = kosul.Sayi("gunlukEnFazlaMg");
        var miligram = IlacMetni.Miligram(kalem.IlacAdi);
        var birim = IlacMetni.GunlukBirim(kalem.Doz);
        if (miligram is null || birim is null)
        {
            return Edilemedi(kural, $"Günlük doz hesaplanamadı (ilaç: {kalem.IlacAdi}, kullanım: {kalem.Doz}). Dozu elle kontrol edin; sınır günde {Sayi(sinir)} mg.");
        }
        var gunluk = miligram.Value * birim.Value;
        return gunluk > sinir
            ? Ihlal(kural, $"Günlük doz {Sayi(gunluk)} mg; sınır {Sayi(sinir)} mg.")
            : Uygun(kural, $"Günlük doz {Sayi(gunluk)} mg, sınırın ({Sayi(sinir)} mg) altında.");
    }
}
