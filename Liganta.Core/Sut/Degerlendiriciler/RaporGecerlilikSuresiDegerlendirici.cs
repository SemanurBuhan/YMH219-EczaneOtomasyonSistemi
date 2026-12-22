using Liganta.Core.Receteler;

namespace Liganta.Core.Sut.Degerlendiriciler;

public sealed class RaporGecerlilikSuresiDegerlendirici : SutKuralDegerlendirici
{
    public override SutKuralTipi Tip => SutKuralTipi.RaporGecerlilikSuresi;

    protected override KuralBulgusu Degerlendir(KuralKosulu kosul, SutKurali kural, ReceteKalemi kalem, SutKontrolBaglami baglam)
    {
        var enFazlaAy = kosul.TamSayi("enFazlaAy");
        if (!kalem.RaporluMu)
        {
            return Ihlal(kural, "Bu ilaç raporla verilir; reçetede rapor yok.");
        }
        var rapor = baglam.KaleminRaporu(kalem);
        if (rapor is null)
        {
            return Edilemedi(kural, "Reçetedeki rapor bulunamadı; raporu MEDULA'dan kontrol edin.");
        }
        if (!rapor.GecerliMi(baglam.Tarih))
        {
            return Ihlal(kural, $"{rapor.RaporNo} numaralı rapor reçete tarihinde geçerli değil ({Tarih(rapor.Baslangic)} – {Tarih(rapor.Bitis)}).");
        }
        if (rapor.Bitis > rapor.Baslangic.AddMonths(enFazlaAy))
        {
            return Ihlal(kural, $"Rapor süresi {enFazlaAy} ayı aşıyor ({Tarih(rapor.Baslangic)} – {Tarih(rapor.Bitis)}).");
        }
        return Uygun(kural, $"Rapor {Tarih(rapor.Bitis)} tarihine kadar geçerli.");
    }
}
