using Liganta.Core.Receteler;

namespace Liganta.Core.Sut.Degerlendiriciler;

public sealed class TaniEndikasyonDegerlendirici : SutKuralDegerlendirici
{
    public override SutKuralTipi Tip => SutKuralTipi.TaniEndikasyonEslesmesi;

    protected override KuralBulgusu Degerlendir(KuralKosulu kosul, SutKurali kural, ReceteKalemi kalem, SutKontrolBaglami baglam)
    {
        var gerekli = kosul.Mantik("endikasyonGerekli", true);
        var taniKodlari = kosul.Liste("taniKodlari");
        var rapor = baglam.KaleminRaporu(kalem);
        if (rapor is null)
        {
            return gerekli
                ? Ihlal(kural, "Reçetede tanı (endikasyon) görünmüyor; ilacın hangi tanıyla yazıldığını kontrol edin.")
                : Uygun(kural, "Bu kural için tanı zorunlu değil.");
        }
        if (taniKodlari.Count > 0 && !taniKodlari.Any(k => rapor.TaniKodu.StartsWith(k, StringComparison.OrdinalIgnoreCase)))
        {
            return Ihlal(kural, $"Rapordaki tanı ({rapor.TaniKodu}) bu ilacın endikasyonlarında yok: {string.Join(", ", taniKodlari)}.");
        }
        return Uygun(kural, $"Tanı {rapor.TaniKodu} ilaçla uyumlu.");
    }
}
