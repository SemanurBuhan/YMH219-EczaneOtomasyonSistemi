using Liganta.Core.Sut.Etkilesimler;

namespace Liganta.Core.Sut;

public static class KontrolEtiketi
{
    public static string Etiket(KuralBulgusu bulgu)
    {
        ArgumentNullException.ThrowIfNull(bulgu);
        return bulgu.Durum switch
        {
            KontrolDurumu.Uygun => "Uygun",
            KontrolDurumu.KontrolEdilemedi => "Elle bakın",
            KontrolDurumu.Risk => "Kesinti riski",
            _ => bulgu.Tip switch
            {
                SutKuralTipi.MiktarSiniri => "Miktar fazla",
                SutKuralTipi.Doz => "Doz fazla",
                SutKuralTipi.RaporGecerlilikSuresi or SutKuralTipi.BelgeSarti => "Rapor eksik",
                SutKuralTipi.LaboratuvarEsigi => "Değer eksik",
                SutKuralTipi.SureVeAra or SutKuralTipi.IlacGecmisiOnKosulu => "Erken alım",
                SutKuralTipi.UzmanHekimBransi => "Branş uygun değil",
                SutKuralTipi.TaniEndikasyonEslesmesi => "Tanı uyumsuz",
                SutKuralTipi.RaporsuzKombinasyonYasagi => "Rapor gerekli",
                _ => "Uyarı"
            }
        };
    }

    public static string Etiket(EtkilesimBulgusu bulgu)
    {
        ArgumentNullException.ThrowIfNull(bulgu);
        return bulgu.Tur == EtkilesimTuru.IlacBesin ? "Besin uyarısı" : "Etkileşim";
    }

    public static string Etiket(KalemKontrolSonucu kalem)
    {
        ArgumentNullException.ThrowIfNull(kalem);
        var sut = kalem.Sorunlar.FirstOrDefault();
        var etkilesim = kalem.Etkilesimler.FirstOrDefault();
        if (etkilesim is not null && (sut is null || etkilesim.Durum > sut.Durum))
        {
            return Etiket(etkilesim);
        }
        return sut is null ? "Uygun" : Etiket(sut);
    }

    public static string KisaAd(string ilacAdi)
    {
        ArgumentNullException.ThrowIfNull(ilacAdi);
        var kelimeler = ilacAdi.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var birim = Array.FindIndex(kelimeler, k => k is "mg" or "mcg" or "g" or "ml" or "IU" or "µg");
        var adet = birim >= 1 ? birim + 1 : Math.Min(3, kelimeler.Length);
        return string.Join(' ', kelimeler.Take(adet));
    }
}
