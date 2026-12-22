using Liganta.Core.Receteler;

namespace Liganta.Core.Sut.Degerlendiriciler;

public sealed class IlacGecmisiDegerlendirici : SutKuralDegerlendirici
{
    public override SutKuralTipi Tip => SutKuralTipi.IlacGecmisiOnKosulu;

    protected override KuralBulgusu Degerlendir(KuralKosulu kosul, SutKurali kural, ReceteKalemi kalem, SutKontrolBaglami baglam)
    {
        var gun = kosul.TamSayi("gecmisGun");
        var oncekiAtc = kosul.Liste("oncekiAtc");
        var baslangic = baglam.Tarih.AddDays(-gun);
        var donemdekiler = baglam.Gecmis.Where(g => g.Tarih >= baslangic).ToList();
        if (oncekiAtc.Count > 0)
        {
            var onKosul = donemdekiler.FirstOrDefault(g => g.AtcKodu is not null && oncekiAtc.Any(a => g.AtcKodu.StartsWith(a, StringComparison.OrdinalIgnoreCase)));
            return onKosul is null
                ? Ihlal(kural, $"Son {gun} günde ön koşul ilacı ({string.Join(", ", oncekiAtc)}) kullanılmamış.")
                : Uygun(kural, $"Ön koşul sağlanmış: {onKosul.IlacAdi} ({Tarih(onKosul.Tarih)}).");
        }
        var devamEden = donemdekiler
            .Where(g => kalem.IlacUyarMi(g.EtkenMadde, g.AtcKodu) && g.BitisTarihi > baglam.Tarih)
            .OrderByDescending(g => g.BitisTarihi)
            .FirstOrDefault();
        return devamEden is null
            ? Uygun(kural, $"Son {gun} günde aynı ilaçtan bitmemiş tedavi yok.")
            : Ihlal(kural, $"{Tarih(devamEden.Tarih)} tarihinde {devamEden.KutuAdedi} kutu {devamEden.IlacAdi} verilmiş; ilaç {Tarih(devamEden.BitisTarihi)} tarihine kadar yetiyor.");
    }
}
