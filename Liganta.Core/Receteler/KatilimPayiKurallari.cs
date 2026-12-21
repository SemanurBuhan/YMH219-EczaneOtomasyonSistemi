using Liganta.Core.Metin;

namespace Liganta.Core.Receteler;

public static class KatilimPayiKurallari
{
    public const decimal CalisanOrani = 0.20m;

    public const decimal EmekliOrani = 0.10m;

    public static IReadOnlyList<ReceteKatilimDonemi> ReceteDonemleri { get; } =
    [
        new(new DateOnly(2026, 1, 1), 3, 3.76m, 1.25m, "SUT 1.8.2, Resmî Gazete 31.12.2025 sayı 33124, yürürlük 1.1.2026")
    ];

    private static readonly string[] BirKutuSayilanIfadeler =
    [
        "enjeksiyon", "enjektor", "enjektabl", "ampul", "flakon", "kalem", "infuzyon", "serum", "mama", "enteral", "beslenme", "majistral"
    ];

    public static decimal IlacOrani(KatilimStatusu statu, bool gecerliRaporluMu) => statu switch
    {
        KatilimStatusu.Muaf => 0m,
        _ when gecerliRaporluMu => 0m,
        KatilimStatusu.Emekli => EmekliOrani,
        _ => CalisanOrani
    };

    public static ReceteKatilimDonemi DonemBul(DateOnly receteTarihi) =>
        ReceteDonemleri.Where(d => d.GecerlilikBaslangici <= receteTarihi).MaxBy(d => d.GecerlilikBaslangici)
        ?? ReceteDonemleri.MinBy(d => d.GecerlilikBaslangici)!;

    public static bool BirKutuSayilirMi(string ilacAdi)
    {
        var katli = TurkceArama.Katla(ilacAdi ?? string.Empty);
        return BirKutuSayilanIfadeler.Any(katli.Contains);
    }

    public static int SayilanKutu(ReceteKalemi kalem)
    {
        ArgumentNullException.ThrowIfNull(kalem);
        return BirKutuSayilirMi(kalem.IlacAdi) ? Math.Min(1, kalem.EslenenAdet) : kalem.EslenenAdet;
    }

    public static decimal ReceteBasiPay(KatilimStatusu statu, int kutuSayisi, DateOnly receteTarihi)
    {
        if (statu == KatilimStatusu.Muaf || kutuSayisi <= 0)
        {
            return 0m;
        }
        var donem = DonemBul(receteTarihi);
        return donem.SabitPay + Math.Max(0, kutuSayisi - donem.SabitKutuSayisi) * donem.EkKutuBasinaPay;
    }
}
