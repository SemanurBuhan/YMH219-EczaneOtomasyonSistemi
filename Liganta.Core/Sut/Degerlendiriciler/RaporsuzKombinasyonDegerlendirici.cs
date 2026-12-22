using Liganta.Core.Receteler;

namespace Liganta.Core.Sut.Degerlendiriciler;

public sealed class RaporsuzKombinasyonDegerlendirici : SutKuralDegerlendirici
{
    public override SutKuralTipi Tip => SutKuralTipi.RaporsuzKombinasyonYasagi;

    protected override KuralBulgusu Degerlendir(KuralKosulu kosul, SutKurali kural, ReceteKalemi kalem, SutKontrolBaglami baglam)
    {
        var raporGerekli = kosul.Mantik("raporGerekli", true);
        var birlikteAtc = kosul.Liste("birlikteAtc");
        var raporlu = baglam.KaleminRaporu(kalem)?.GecerliMi(baglam.Tarih) == true;
        if (raporlu || !raporGerekli)
        {
            return Uygun(kural, raporlu ? "Kombinasyon geçerli raporla yazılmış." : "Bu kombinasyon için rapor gerekmiyor.");
        }
        if (birlikteAtc.Count == 0)
        {
            return Ihlal(kural, "Bu kombinasyon ilaç raporsuz verilmez; reçetede geçerli rapor yok.");
        }
        var birlikte = baglam.Recete.Kalemler.FirstOrDefault(k => k.Id != kalem.Id && k.AtcKodu is not null
            && birlikteAtc.Any(a => k.AtcKodu.StartsWith(a, StringComparison.OrdinalIgnoreCase)));
        return birlikte is null
            ? Uygun(kural, "Reçetede bu ilaçla kombinasyon oluşturan başka ilaç yok.")
            : Ihlal(kural, $"{kalem.IlacAdi} ile {birlikte.IlacAdi} raporsuz birlikte verilmez.");
    }
}
