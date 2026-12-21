using Liganta.Core.Receteler;
using Liganta.Core.Urunler;

namespace Liganta.Core.DisSistemler;

public static class DemoEReceteleri
{
    private static readonly IReadOnlyList<Tanim> Tanimlar =
    [
        new("1MK2601", "Mehmet Kaya", "Dr. Selim Ateş", "İç hastalıkları", ReceteTuru.Normal, KatilimStatusu.Emekli,
        [
            new("Atorvastatin 20 mg 30 film tablet", "Atorvastatin", "C10AA05", "1x1", 1, 30, new("RP2026-1041", "E78.0", "Saf hiperkolesterolemi", -200, 165)),
            new("Metformin 1000 mg 100 film tablet", "Metformin hidroklorür", "A10BA02", "2x1", 1, 50, new("RP2026-1042", "E11", "Tip 2 diyabet", -200, 165))
        ]),
        new("1MK2602", "Mehmet Kaya", "Dr. Selim Ateş", "İç hastalıkları", ReceteTuru.Normal, KatilimStatusu.Emekli,
        [
            new("Pantoprazol 40 mg 28 enterik tablet", "Pantoprazol", "A02BC02", "1x1", 1, 28)
        ]),
        new("1MK2603", "Mehmet Kaya", "Dr. Nur Güler", "Kulak burun boğaz", ReceteTuru.Normal, KatilimStatusu.Emekli,
        [
            new("Amoksisilin ve klavulanik asit 1000 mg 14 film tablet", "Amoksisilin, klavulanik asit", "J01CR02", "2x1", 1, 7)
        ]),
        new("2FS2601", "Fatma Şahin", "Dr. Kemal Aydın", "Kardiyoloji", ReceteTuru.Normal, KatilimStatusu.Emekli,
        [
            new("Ramipril 5 mg 28 tablet", "Ramipril", "C09AA05", "1x1", 1, 28),
            new("Amlodipin 10 mg 30 tablet", "Amlodipin besilat", "C08CA01", "1x1", 1, 30)
        ]),
        new("3AD2601", "Ali Demir", "Dr. Derya Koç", "Endokrinoloji", ReceteTuru.Normal, KatilimStatusu.Calisan,
        [
            new("Levotiroksin sodyum 100 mcg 50 tablet", "Levotiroksin sodyum", "H03AA01", "1x1", 1, 50, new("RP2026-2210", "E03.9", "Hipotiroidi", -90, 275))
        ]),
        new("4ZA2601", "Zeynep Arslan", "Dr. Burak Şen", "Aile hekimliği", ReceteTuru.Normal, KatilimStatusu.Calisan,
        [
            new("Azitromisin 500 mg 3 film tablet", "Azitromisin", "J01FA10", "1x1", 1, 3),
            new("Desloratadin 5 mg 20 film tablet", "Desloratadin", "R06AX27", "1x1", 1, 20)
        ]),
        new("5HC2601", "Hasan Çelik", "Dr. Kemal Aydın", "Kardiyoloji", ReceteTuru.Normal, KatilimStatusu.Muaf,
        [
            new("Klopidogrel 75 mg 28 film tablet", "Klopidogrel", "B01AC04", "1x1", 1, 28, new("RP2026-3307", "I25.1", "Koroner arter hastalığı", -30, 335)),
            new("Rosuvastatin 10 mg 28 film tablet", "Rosuvastatin", "C10AA07", "1x1", 1, 28, new("RP2026-3307", "I25.1", "Koroner arter hastalığı", -30, 335))
        ]),
        new("6EY2601", "Elif Yıldırım", "Dr. Can Yalın", "Psikiyatri", ReceteTuru.Yesil, KatilimStatusu.Calisan,
        [
            new("Alprazolam 0,5 mg 30 tablet", "Alprazolam", "N05BA12", "1x1", 1, 30)
        ])
    ];

    public static IReadOnlyList<string> Numaralar { get; } = Tanimlar.Select(t => t.EReceteNo).ToList();

    public static IReadOnlyList<string> HastaninNumaralari(string hastaAdSoyad)
    {
        var aranan = Metin.TurkceArama.Katla((hastaAdSoyad ?? string.Empty).Trim());
        return Tanimlar.Where(t => Metin.TurkceArama.Katla(t.HastaAdSoyad) == aranan).Select(t => t.EReceteNo).ToList();
    }

    public static EReceteBilgisi? Bul(string eReceteNo, DateOnly bugun)
    {
        var tanim = Tanimlar.FirstOrDefault(t => string.Equals(t.EReceteNo, eReceteNo?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (tanim is null)
        {
            return null;
        }
        var ilaclar = tanim.Ilaclar.Select(i => new EReceteIlacBilgisi(
            i.IlacAdi, i.EtkenMadde, i.AtcKodu, i.Doz, i.KutuAdedi, i.KullanimSuresiGun,
            i.Rapor is { } r ? new EReceteRaporBilgisi(r.RaporNo, r.TaniKodu, r.TaniAdi, bugun.AddDays(r.BaslangicGunFarki), bugun.AddDays(r.BitisGunFarki)) : null))
            .ToList();
        return new EReceteBilgisi(tanim.EReceteNo, tanim.HastaAdSoyad, tanim.DoktorAdi, tanim.DoktorBransi, bugun, tanim.ReceteTuru, tanim.KatilimStatusu, ilaclar);
    }

    private sealed record Tanim(string EReceteNo, string HastaAdSoyad, string DoktorAdi, string DoktorBransi, ReceteTuru ReceteTuru, KatilimStatusu KatilimStatusu, IReadOnlyList<IlacTanimi> Ilaclar);

    private sealed record IlacTanimi(string IlacAdi, string EtkenMadde, string AtcKodu, string Doz, int KutuAdedi, int KullanimSuresiGun, RaporTanimi? Rapor = null);

    private sealed record RaporTanimi(string RaporNo, string TaniKodu, string TaniAdi, int BaslangicGunFarki, int BitisGunFarki);
}
