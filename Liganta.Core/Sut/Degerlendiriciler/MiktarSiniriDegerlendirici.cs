using Liganta.Core.Receteler;

namespace Liganta.Core.Sut.Degerlendiriciler;

public sealed class MiktarSiniriDegerlendirici : SutKuralDegerlendirici
{
    public override SutKuralTipi Tip => SutKuralTipi.MiktarSiniri;

    protected override KuralBulgusu Degerlendir(KuralKosulu kosul, SutKurali kural, ReceteKalemi kalem, SutKontrolBaglami baglam)
    {
        var enFazla = kosul.TamSayi("enFazlaAdet");
        var gun = kosul.TamSayi("gunAraligi");
        var baslangic = baglam.Tarih.AddDays(-gun);
        var simdiki = kalem.KutuAdedi * IlacMetni.KutudakiAdet(kalem.IlacAdi);
        var onceki = AyniKapsamdakiGecmis(kural, baglam)
            .Where(g => g.Tarih >= baslangic)
            .Sum(g => g.KutuAdedi * IlacMetni.KutudakiAdet(g.IlacAdi));
        var toplam = simdiki + onceki;
        return toplam > enFazla
            ? Ihlal(kural, $"{gun} günde {toplam} adet oluyor (bu reçete {simdiki}, önceki {onceki}); sınır {enFazla} adet.")
            : Uygun(kural, $"{gun} günde {toplam} adet, sınır {enFazla} adet.");
    }
}
