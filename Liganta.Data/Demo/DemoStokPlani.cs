using Bogus;
using Liganta.Core.Urunler;

namespace Liganta.Data.Demo;

public sealed class DemoStokPlani
{
    public const int GecmisGunSayisi = 90;

    public const double TukenmisOrani = 0.05;

    public const double KritikOrani = 0.09;

    public const double MiadiYaklasanOrani = 0.08;

    public const decimal PahaliIlacSiniri = 5000m;

    public const decimal SeyrekSatisSiniri = 1000m;

    private const decimal RaftaTutulanPahaliIlacSiniri = 20000m;

    public static bool PahaliMi(decimal fiyat) => fiyat > PahaliIlacSiniri;

    public static int EnAzKritikStok(decimal fiyat) => PahaliMi(fiyat) ? 0 : fiyat > SeyrekSatisSiniri ? 1 : 2;

    public static int PahaliIlacStogu(decimal fiyat, Randomizer zar)
    {
        ArgumentNullException.ThrowIfNull(zar);
        return fiyat <= RaftaTutulanPahaliIlacSiniri || zar.Bool(0.25f) ? 1 : 0;
    }

    private static readonly string[] CokSatanAtcler =
    [
        "N02BE", "M01AE", "M01AB", "M02A", "J01CR", "J01CA", "J01DC", "J01DD", "J01FA", "R06AX", "R06AE", "R05", "R01AD", "R01AA", "R03AC", "R03DC",
        "A02BC", "A02BA", "A03", "A07", "A11", "A12", "C10AA", "A10BA", "A10BB", "C09", "C08CA", "C07AB", "C03", "B01AC", "H03AA", "S01", "D07", "N06AB"
    ];

    private static readonly string[] KisMevsimiAtcleri = ["J01", "R05", "R06", "R01", "N02BE", "M01AE"];

    public static double Populerlik(DemoIlacSatiri ilac)
    {
        ArgumentNullException.ThrowIfNull(ilac);
        if (PahaliMi(ilac.Fiyat))
        {
            return 0;
        }
        var agirlik = ilac.Fiyat > SeyrekSatisSiniri ? 0.3 : 1.0;
        if (ilac.TemelIlac)
        {
            agirlik *= 1.8;
        }
        if (!ilac.Receteli)
        {
            agirlik *= 2.2;
        }
        if (CokSatanAtcler.Any(ilac.AtcKodu.StartsWith))
        {
            agirlik *= 4;
        }
        if (KisMevsimiAtcleri.Any(ilac.AtcKodu.StartsWith))
        {
            agirlik *= 1.5;
        }
        if (ilac.AtcKodu.StartsWith('L') || ilac.AtcKodu.StartsWith('P'))
        {
            agirlik *= 0.2;
        }
        agirlik *= ilac.ReceteTuru switch
        {
            ReceteTuru.Yesil => 0.6,
            ReceteTuru.Kirmizi => 0.3,
            ReceteTuru.Mor or ReceteTuru.Turuncu => 0.04,
            _ => 1.0
        };
        return agirlik;
    }

    public static double Populerlik(DemoIlacDisiSatiri urun)
    {
        ArgumentNullException.ThrowIfNull(urun);
        return urun.Kategori switch
        {
            UrunKategorisi.MedikalMalzeme when urun.Ad.Contains("Stribi", StringComparison.Ordinal) || urun.Ad.Contains("Maske", StringComparison.Ordinal) => 4.0,
            UrunKategorisi.BebekUrunu when urun.Ad.Contains("Bezi", StringComparison.Ordinal) => 4.0,
            UrunKategorisi.BesinTakviyesi => 2.4,
            UrunKategorisi.Dermokozmetik => 1.8,
            _ => 1.6
        };
    }

    public static int GunlukSatisSayisi(DateOnly gun, Randomizer zar)
    {
        ArgumentNullException.ThrowIfNull(zar);
        var gunCarpani = gun.DayOfWeek switch
        {
            DayOfWeek.Monday => 1.12,
            DayOfWeek.Saturday => 0.78,
            DayOfWeek.Sunday => 0.28,
            _ => 1.0
        };
        var mevsim = gun.Month is 12 or 1 or 2 ? 1.12 : gun.Month == 11 ? 1.05 : 1.0;
        return (int)Math.Round(46 * gunCarpani * mevsim * (0.85 + zar.Double() * 0.3));
    }

    public static int KalemSayisi(Randomizer zar)
    {
        ArgumentNullException.ThrowIfNull(zar);
        var sayi = zar.Double();
        return sayi < 0.55 ? 1 : sayi < 0.85 ? 2 : sayi < 0.97 ? 3 : 4;
    }

    public static TimeSpan SatisSaati(Randomizer zar)
    {
        ArgumentNullException.ThrowIfNull(zar);
        int[] saatler = [9, 9, 10, 10, 10, 11, 11, 11, 12, 12, 13, 14, 14, 15, 15, 16, 16, 16, 17, 17, 17, 18, 18, 19];
        return new TimeSpan(saatler[zar.Int(0, saatler.Length - 1)], zar.Int(0, 59), zar.Int(0, 59));
    }
}
