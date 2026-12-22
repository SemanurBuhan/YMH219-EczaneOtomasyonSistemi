using Liganta.Core.Metin;
using Liganta.Core.Receteler;

namespace Liganta.Core.Sut.Degerlendiriciler;

public sealed class UzmanHekimBransiDegerlendirici : SutKuralDegerlendirici
{
    public override SutKuralTipi Tip => SutKuralTipi.UzmanHekimBransi;

    protected override KuralBulgusu Degerlendir(KuralKosulu kosul, SutKurali kural, ReceteKalemi kalem, SutKontrolBaglami baglam)
    {
        var branslar = kosul.Liste("branslar");
        if (branslar.Count == 0)
        {
            throw new SutHatasi("Kural koşulunda \"branslar\" listesi boş.");
        }
        var izinli = string.Join(", ", branslar);
        if (baglam.KaleminRaporu(kalem)?.GecerliMi(baglam.Tarih) == true)
        {
            return Uygun(kural, "İlaç geçerli uzman raporuyla yazılmış.");
        }
        var brans = baglam.Recete.DoktorBransi;
        if (string.IsNullOrWhiteSpace(brans))
        {
            return Ihlal(kural, $"Hekim branşı reçetede yok; bu ilacı {izinli} uzmanı yazmalı.");
        }
        return branslar.Any(b => TurkceArama.Iceriyor(brans, b))
            ? Uygun(kural, $"Hekim branşı uygun ({brans}).")
            : Ihlal(kural, $"Hekim branşı {brans}; bu ilacı {izinli} uzmanı yazmalı.");
    }
}
