using Liganta.Core.Receteler;

namespace Liganta.Core.Sut.Degerlendiriciler;

public sealed class BelgeSartiDegerlendirici : SutKuralDegerlendirici
{
    public override SutKuralTipi Tip => SutKuralTipi.BelgeSarti;

    protected override KuralBulgusu Degerlendir(KuralKosulu kosul, SutKurali kural, ReceteKalemi kalem, SutKontrolBaglami baglam)
    {
        var belge = kosul.Metin("belge");
        var rapor = baglam.KaleminRaporu(kalem);
        if (!kalem.RaporluMu)
        {
            return Ihlal(kural, $"Bu ilaç için {belge} gerekli; reçetede yok.");
        }
        if (rapor is null)
        {
            return Edilemedi(kural, $"Reçetedeki {belge} bulunamadı; MEDULA'dan kontrol edin.");
        }
        return rapor.GecerliMi(baglam.Tarih)
            ? Uygun(kural, $"{belge} var ({rapor.RaporNo}, {Tarih(rapor.Bitis)} tarihine kadar).")
            : Ihlal(kural, $"{belge} ({rapor.RaporNo}) reçete tarihinde geçerli değil.");
    }
}
