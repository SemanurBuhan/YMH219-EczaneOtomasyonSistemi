using Bogus;
using Liganta.Core.Hastalar;
using Liganta.Core.Metin;

namespace Liganta.Data.Demo;

internal sealed record DemoHastaTanimi(string AdSoyad, string Telefon, int DogumYili, bool SmsIzni, IReadOnlyList<DemoKronikIlacTanimi> Ilaclar, int? VeresiyeSatisi = null);

internal sealed record DemoKronikIlacTanimi(string Ad, int AlimGunFarki, int SureGun, int? RaporGun);

internal static class DemoHastaListesi
{
    public static readonly IReadOnlyList<DemoHastaTanimi> Hastalar =
    [
        new("Ahmet Yılmaz", "5550001000", 1957, true, [new("Ator 20 mg 30 film tablet", -12, 30, null)], 1),
        new("Ayşe Aydın", "5550001007", 1962, false, [], 0),
        new("Mustafa Özkan", "5550001014", 1950, false, [], 1),
        new("Emine Korkmaz", "5550001021", 1968, false, [new("Euthyrox 100 mcg 50 tablet", -8, 30, null)]),
        new("Hüseyin Aksoy", "5550001028", 1974, true, []),
        new("Hatice Polat", "5550001035", 1955, false, [], 2),
        new("İbrahim Taş", "5550001042", 1981, false, [new("Glifor 1000 mg 100 film tablet", -15, 30, null)]),
        new("Meryem Güneş", "5550001049", 1990, false, [], 3),
        new("Osman Kılıç", "5550001056", 1946, true, []),
        new("Zehra Bulut", "5550001063", 1977, false, [new("Diamicron MR 60 mg 30 tablet", -3, 30, null)]),
        new("Yusuf Ateş", "5550001070", 1985, false, [], 1),
        new("Hanife Şimşek", "5550001077", 1952, false, []),
        new("Ramazan Yavuz", "5550001084", 1966, true, [new("Coversyl 5 mg 30 film tablet", -18, 30, null)], 1),
        new("Sevim Acar", "5550001091", 1959, false, []),
        new("Murat Doğan", "5550001098", 1983, false, []),
        new("Gülşen Erdem", "5550001105", 1971, false, [new("Ator 20 mg 30 film tablet", -10, 30, null)], 3),
        new("Kemal Bozkurt", "5550001112", 1949, true, []),
        new("Nurcan Tekin", "5550001119", 1988, false, [], 2),
        new("Halil Çakır", "5550001126", 1963, false, [new("Euthyrox 100 mcg 50 tablet", -6, 30, null)]),
        new("Songül Keskin", "5550001133", 1979, false, []),
        new("Recep Ünal", "5550001140", 1956, true, [], 1),
        new("Derya Karaca", "5550001147", 1994, false, [new("Glifor 1000 mg 100 film tablet", -21, 30, null)]),
        new("Süleyman Avcı", "5550001154", 1951, false, [], 1),
        new("Filiz Sönmez", "5550001161", 1973, false, [], 0),
        new("Cemal Işık", "5550001168", 1960, true, [new("Diamicron MR 60 mg 30 tablet", -14, 30, null)]),
        new("Hülya Toprak", "5550001175", 1969, false, [], 2),
        new("Erkan Başaran", "5550001182", 1987, false, []),
        new("Nermin Duman", "5550001189", 1954, false, [new("Coversyl 5 mg 30 film tablet", -2, 30, null)], 3),
        new("Serkan Uysal", "5550001196", 1991, true, []),
        new("Şerife Karataş", "5550001203", 1947, false, []),
        new("Tuncay Ergin", "5550001210", 1976, false, [new("Ator 20 mg 30 film tablet", -12, 30, null)], 1),
        new("Gönül Sezer", "5550001217", 1965, false, []),
        new("Volkan Demirtaş", "5550001224", 1989, true, [], 1),
        new("Melek Çetin", "5550001231", 1982, false, [new("Euthyrox 100 mcg 50 tablet", -8, 30, null)])
    ];

    public const int ReceteHastasiSayisi = 240;

    private static readonly string[] Adlar =
    [
        "Ahmet", "Mehmet", "Mustafa", "Ali", "Hüseyin", "Hasan", "İbrahim", "Murat", "Yusuf", "Osman", "Ramazan", "Hakan", "Kemal", "Selim", "Serkan", "Halil", "Süleyman", "Mahmut", "Recep", "Salih",
        "Ayşe", "Fatma", "Emine", "Hatice", "Zeynep", "Meryem", "Elif", "Leyla", "Sibel", "Derya", "Melek", "Esra", "Hanife", "Nurcan", "Hülya", "Yasemin", "Kübra", "Zehra", "Nermin", "Songül"
    ];

    private static readonly string[] Soyadlar =
    [
        "Akın", "Alkan", "Altun", "Ateş", "Ayhan", "Bayram", "Bilgiç", "Ceylan", "Coşkun", "Dağ", "Durmaz", "Eren", "Gök", "Gündüz", "Işık", "Kaplan", "Koçak", "Oral", "Özer", "Sarı", "Soylu", "Taşkın", "Tuna", "Uslu", "Yalçın"
    ];

    public static IReadOnlyList<Hasta> ReceteHastalari(Randomizer zar, DateOnly bugun, DateTime simdi)
    {
        ArgumentNullException.ThrowIfNull(zar);
        var dolu = Hastalar.Select(h => TurkceArama.Katla(h.AdSoyad)).ToHashSet();
        var sonuc = new List<Hasta>(ReceteHastasiSayisi);
        while (sonuc.Count < ReceteHastasiSayisi)
        {
            var ad = $"{Adlar[zar.Int(0, Adlar.Length - 1)]} {Soyadlar[zar.Int(0, Soyadlar.Length - 1)]}";
            if (!dolu.Add(TurkceArama.Katla(ad)))
            {
                continue;
            }
            var yas = zar.Double() switch { < 0.12 => zar.Int(2, 15), < 0.45 => zar.Int(20, 49), _ => zar.Int(50, 84) };
            sonuc.Add(new Hasta(ad, null, TelefonNumarasi.Olustur($"55500{20000 + sonuc.Count * 7}"), bugun.AddYears(-yas).AddDays(-zar.Int(1, 360)), simdi.AddDays(-95)));
        }
        return sonuc;
    }
}
