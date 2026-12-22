using System.Globalization;

namespace Liganta.Core.Sut.Takip;

public static class SutKuralMetni
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static string Tarih(DateOnly tarih) => tarih.ToString("d MMMM yyyy", Turkce);

    public static string Kapsam(SutKurali kural)
    {
        ArgumentNullException.ThrowIfNull(kural);
        var kapsam = kural.KapsamTipi switch
        {
            SutKapsamTipi.Atc => $"ATC {kural.KapsamDegeri}",
            SutKapsamTipi.EtkenMadde => $"etken madde {kural.KapsamDegeri}",
            SutKapsamTipi.UrunGrubu => $"ürün grubu {kural.KapsamDegeri.Replace('-', ' ')}",
            SutKapsamTipi.ReceteTuru => $"{kural.KapsamDegeri} reçete",
            _ => kural.KapsamDegeri
        };
        return kural.RiskliGrup is { } grup ? $"{grup.Ad()} ({kapsam})" : kapsam;
    }

    public static string Gecerlilik(SutKurali kural)
    {
        ArgumentNullException.ThrowIfNull(kural);
        return kural.GecerlilikBitis is { } bitis
            ? $"{Tarih(kural.GecerlilikBaslangic)} - {Tarih(bitis)}"
            : $"{Tarih(kural.GecerlilikBaslangic)} tarihinden itibaren";
    }

    public static string KuralaDonusmusHali(SutKurali kural)
    {
        ArgumentNullException.ThrowIfNull(kural);
        return $"{Kapsam(kural)}: {kural.Aciklama.TrimEnd('.')}. Geçerlilik {Tarih(kural.GecerlilikBaslangic)}. Kod {kural.Kod}.";
    }
}
