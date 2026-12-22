using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Liganta.Core.Arayuzler;
using Liganta.Core.Metin;
using Liganta.Core.Receteler;
using Liganta.Core.Sut;
using Liganta.Core.Urunler;

namespace Liganta.Core.DisSistemler.EReceteUretimi;

public sealed partial class EReceteUretici
{
    public const int EnFazlaKalem = 5;
    public const int EnFazlaKardes = 2;
    public const int DenemeSayisi = 80;
    public const double KardesOrani = 0.2;

    private const string NumaraKarakterleri = "ABCDEFGHJKLMNPRSTUVYZ0123456789";

    private static readonly string[] Adlar =
    [
        "Ahmet", "Mehmet", "Mustafa", "Ali", "Hüseyin", "Hasan", "İbrahim", "Murat", "Emre", "Yusuf", "Ömer", "Kadir", "Baran", "Azad", "Serhat",
        "Ayşe", "Fatma", "Emine", "Hatice", "Zeynep", "Meryem", "Şerife", "Sultan", "Hacer", "Merve", "Büşra", "Berfin", "Rojin", "Delal", "Songül"
    ];

    private static readonly string[] Soyadlar =
    [
        "Yılmaz", "Kaya", "Demir", "Şahin", "Çelik", "Yıldız", "Öztürk", "Aydın", "Özdemir", "Doğan", "Kılıç", "Aslan", "Çetin", "Kara", "Kurt",
        "Özkan", "Şimşek", "Polat", "Erdoğan", "Aktaş", "Güneş", "Bulut", "Tekin", "Avcı", "Bozkurt", "Uçar", "Ekinci", "Tunç", "Akbaş", "Oruç"
    ];

    private readonly IEReceteUretimKaynagi _kaynak;
    private readonly ISutKuralMotoru _motor;

    public EReceteUretici(IEReceteUretimKaynagi kaynak, ISutKuralMotoru? motor = null)
    {
        ArgumentNullException.ThrowIfNull(kaynak);
        _kaynak = kaynak;
        _motor = motor ?? new SutKuralMotoru();
    }

    public static ulong Tohum(string eReceteNo)
    {
        var ozet = SHA256.HashData(Encoding.UTF8.GetBytes(EReceteBicimi.Dogrula(eReceteNo)));
        return BitConverter.ToUInt64(ozet, 0);
    }

    public async Task<UretilenEReceteler?> UretAsync(string eReceteNo, DateOnly bugun, ReceteSenaryosu senaryo = ReceteSenaryosu.Rastgele, CancellationToken iptal = default)
    {
        var no = EReceteBicimi.Dogrula(eReceteNo);
        if (!Enum.IsDefined(senaryo))
        {
            throw new ArgumentOutOfRangeException(nameof(senaryo), senaryo, "Tanımsız reçete senaryosu.");
        }
        var ilaclar = (await _kaynak.StoktakiIlaclarAsync(bugun, iptal))
            .Where(i => i.AtcKodu is not null && EReceteBolumleri.Tumu.Any(b => b.Gruplar.Any(g => g.Kapsar(i))))
            .OrderBy(i => i.Ad, StringComparer.Ordinal)
            .ThenBy(i => i.UrunId)
            .ToList();
        if (ilaclar.Count == 0)
        {
            return null;
        }
        var hastalar = (await _kaynak.HastalarAsync(iptal))
            .OrderBy(h => h.AdSoyad, StringComparer.Ordinal)
            .ThenBy(h => h.Id)
            .ToList();
        var kurallar = await _kaynak.KurallarAsync(bugun, iptal);

        var zar = new TohumluZar(Tohum(no));
        var hedef = senaryo switch
        {
            ReceteSenaryosu.Rastgele => RastgeleHedef(zar),
            ReceteSenaryosu.AyniHastayaBirdenCok => ReceteSenaryosu.Uygun,
            _ => senaryo
        };
        var kardesSayisi = senaryo switch
        {
            ReceteSenaryosu.AyniHastayaBirdenCok => 1 + zar.Next(EnFazlaKardes),
            ReceteSenaryosu.Rastgele => zar.NextDouble() < KardesOrani ? 1 + zar.Next(EnFazlaKardes) : 0,
            _ => 0
        };

        var kayitli = hastalar.Count > 0 && zar.NextDouble() < 0.5 ? hastalar[zar.Next(hastalar.Count)] : null;
        var hasta = kayitli ?? YeniHasta(zar, hastalar);
        var statu = Statu(zar);
        IReadOnlyList<GecmisIlac> gecmis = kayitli is null ? [] : await _kaynak.GecmisAsync(kayitli.Id, bugun, iptal);

        var ana = Sec(zar, no, bugun, hedef, ilaclar, kurallar, ref hasta, ref gecmis, statu, hastalar);
        if (ana is null)
        {
            return null;
        }
        var kullanilan = new HashSet<string>(StringComparer.Ordinal) { no };
        var kardesler = new List<EReceteBilgisi>();
        for (var i = 0; i < kardesSayisi; i++)
        {
            var kardesNo = KardesNumarasi(zar, kullanilan);
            var kardesHedef = senaryo == ReceteSenaryosu.Rastgele ? RastgeleHedef(zar) : ReceteSenaryosu.Uygun;
            var sabitHasta = hasta;
            var sabitGecmis = gecmis;
            if (Sec(zar, kardesNo, bugun, kardesHedef, ilaclar, kurallar, ref sabitHasta, ref sabitGecmis, statu, null) is { } kardes)
            {
                kardesler.Add(kardes);
            }
        }
        return new UretilenEReceteler(ana, kardesler);
    }

    public ReceteSenaryosu Siniflandir(EReceteBilgisi bilgi, IReadOnlyList<SutKurali> kurallar, IReadOnlyList<GecmisIlac>? gecmis = null)
    {
        ArgumentNullException.ThrowIfNull(bilgi);
        ArgumentNullException.ThrowIfNull(kurallar);
        var sonuc = KontrolEt(bilgi, kurallar, gecmis ?? []);
        if (sonuc.Kalemler.Any(k => k.Etkilesimler.Count > 0))
        {
            return ReceteSenaryosu.Etkilesimli;
        }
        return sonuc.Kalemler.Any(k => k.SutDurumu != KontrolDurumu.Uygun) ? ReceteSenaryosu.SutUyarili : ReceteSenaryosu.Uygun;
    }

    public static bool SenaryoyaUyarMi(ReceteKontrolSonucu sonuc, ReceteSenaryosu senaryo, bool yalnizcaO = false)
    {
        ArgumentNullException.ThrowIfNull(sonuc);
        var etkilesim = sonuc.Kalemler.Any(k => k.Etkilesimler.Count > 0);
        var sut = sonuc.Kalemler.Any(k => k.SutDurumu != KontrolDurumu.Uygun);
        return senaryo switch
        {
            ReceteSenaryosu.Uygun => !etkilesim && !sut,
            ReceteSenaryosu.SutUyarili => sut && (!yalnizcaO || !etkilesim),
            ReceteSenaryosu.Etkilesimli => etkilesim && (!yalnizcaO || !sut),
            _ => true
        };
    }

    public ReceteKontrolSonucu KontrolEt(EReceteBilgisi bilgi, IReadOnlyList<SutKurali> kurallar, IReadOnlyList<GecmisIlac> gecmis)
    {
        ArgumentNullException.ThrowIfNull(bilgi);
        ArgumentNullException.ThrowIfNull(kurallar);
        ArgumentNullException.ThrowIfNull(gecmis);
        var hastaId = Guid.NewGuid();
        var recete = new Recete(bilgi.EReceteNo, hastaId, bilgi.DoktorAdi, bilgi.DoktorBransi, bilgi.Tarih, bilgi.ReceteTuru, bilgi.KatilimStatusu, DateTime.UtcNow, Guid.NewGuid());
        var raporlar = new Dictionary<string, Rapor>(StringComparer.OrdinalIgnoreCase);
        foreach (var ilac in bilgi.Ilaclar)
        {
            Guid? raporId = null;
            if (ilac.Rapor is { } r)
            {
                if (!raporlar.TryGetValue(r.RaporNo, out var rapor))
                {
                    rapor = new Rapor(hastaId, r.RaporNo, r.TaniKodu, r.TaniAdi, r.Baslangic, r.Bitis);
                    raporlar[r.RaporNo] = rapor;
                }
                raporId = rapor.Id;
            }
            recete.KalemEkle(ilac.IlacAdi, ilac.EtkenMadde, ilac.AtcKodu, ilac.Doz, ilac.KutuAdedi, ilac.KullanimSuresiGun, raporId);
        }
        return _motor.KontrolEt(new SutKontrolBaglami(recete, raporlar.Values.ToList(), gecmis), kurallar);
    }

    private EReceteBilgisi? Sec(TohumluZar zar, string no, DateOnly bugun, ReceteSenaryosu hedef, IReadOnlyList<UretimIlaci> ilaclar, IReadOnlyList<SutKurali> kurallar,
        ref UretimHastasi hasta, ref IReadOnlyList<GecmisIlac> gecmis, KatilimStatusu statu, IReadOnlyList<UretimHastasi>? hastaDegisebilirse)
    {
        EReceteBilgisi? son = null;
        for (var deneme = 0; deneme < DenemeSayisi; deneme++)
        {
            if (hastaDegisebilirse is not null && deneme == DenemeSayisi / 2 && gecmis.Count > 0)
            {
                hasta = YeniHasta(zar, hastaDegisebilirse);
                gecmis = [];
            }
            var aday = AdayOlustur(zar, no, bugun, hedef, ilaclar, hasta, statu);
            son = aday;
            if (SenaryoyaUyarMi(KontrolEt(aday, kurallar, gecmis), hedef, deneme < DenemeSayisi / 2))
            {
                return aday;
            }
        }
        return son;
    }

    private static EReceteBilgisi AdayOlustur(TohumluZar zar, string no, DateOnly bugun, ReceteSenaryosu hedef, IReadOnlyList<UretimIlaci> ilaclar, UretimHastasi hasta, KatilimStatusu statu)
    {
        var bolumler = EReceteBolumleri.Tumu.Where(b => b.Gruplar.Any(g => ilaclar.Any(g.Kapsar))).ToList();
        var bolum = bolumler[zar.Next(bolumler.Count)];
        var secilenler = new List<(UretimIlaci Ilac, IlacGrubu Grup)>();
        var ilkGruplar = bolum.Gruplar.Where(g => ilaclar.Any(g.Kapsar)).ToList();
        var ilkGrup = ilkGruplar[zar.Next(ilkGruplar.Count)];
        var ilkAdaylar = ilaclar.Where(ilkGrup.Kapsar).ToList();
        var ilk = ilkAdaylar[zar.Next(ilkAdaylar.Count)];
        secilenler.Add((ilk, ilkGrup));
        var renk = ilk.ReceteTuru;
        var hedefSayi = renk == ReceteTuru.Normal
            ? 1 + zar.Next(hedef == ReceteSenaryosu.Uygun ? 3 : EnFazlaKalem)
            : 1 + zar.Next(2);
        for (var deneme = 0; secilenler.Count < hedefSayi && deneme < 12; deneme++)
        {
            var grup = bolum.Gruplar[zar.Next(bolum.Gruplar.Count)];
            var adaylar = ilaclar
                .Where(i => grup.Kapsar(i) && i.ReceteTuru == renk && secilenler.All(s => s.Ilac.UrunId != i.UrunId && !AyniEtkenMadde(s.Ilac, i)))
                .ToList();
            if (adaylar.Count > 0)
            {
                secilenler.Add((adaylar[zar.Next(adaylar.Count)], grup));
            }
        }

        var raporlar = new Dictionary<string, EReceteRaporBilgisi>(StringComparer.OrdinalIgnoreCase);
        var kalemler = new List<EReceteIlacBilgisi>();
        foreach (var (ilac, grup) in secilenler)
        {
            EReceteRaporBilgisi? rapor = null;
            if (grup.Raporlu && !raporlar.TryGetValue(grup.TaniKodu, out rapor))
            {
                var baslangic = bugun.AddDays(-zar.Next(15, 300));
                rapor = new EReceteRaporBilgisi($"RP{bugun.Year}-{zar.Next(1000, 10000)}", grup.TaniKodu, grup.TaniAdi, baslangic, baslangic.AddYears(1));
                raporlar[grup.TaniKodu] = rapor;
            }
            var doz = grup.Dozlar[zar.Next(grup.Dozlar.Count)];
            var kutu = renk == ReceteTuru.Normal && zar.NextDouble() < 0.2 ? 2 : 1;
            kalemler.Add(new EReceteIlacBilgisi(ilac.Ad, ilac.EtkenMadde, ilac.AtcKodu, doz, kutu, KullanimSuresi(ilac.Ad, doz, kutu) ?? TahminiSure(grup, zar), rapor));
        }
        var hekim = bolum.Hekimler[zar.Next(bolum.Hekimler.Count)];
        return new EReceteBilgisi(no, hasta.AdSoyad, hekim, bolum.Ad, bugun, renk, statu, kalemler, hasta.TcKimlikNo);
    }

    public static int? KullanimSuresi(string ilacAdi, string doz, int kutuAdedi)
    {
        var eslesme = BirimBicimi().Match(ilacAdi ?? string.Empty);
        var kutudaki = eslesme.Success ? int.Parse(eslesme.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : IlacMetni.KutudakiAdetiBul(ilacAdi);
        if (kutudaki is null)
        {
            return null;
        }
        var gunluk = IlacMetni.GunlukBirim(doz) is { } g && g > 0 ? g : 1m;
        return (int)Math.Clamp(Math.Floor(kutudaki.Value * kutuAdedi / gunluk), 1, 90);
    }

    public static int TahminiSure(IlacGrubu grup, TohumluZar zar)
    {
        ArgumentNullException.ThrowIfNull(grup);
        ArgumentNullException.ThrowIfNull(zar);
        int[] secenekler = grup.AtcOneki.StartsWith("J01", StringComparison.OrdinalIgnoreCase) ? [5, 7, 10]
            : grup.AtcOneki.StartsWith("M01", StringComparison.OrdinalIgnoreCase) || grup.AtcOneki.StartsWith("N02B", StringComparison.OrdinalIgnoreCase) ? [5, 7, 10]
            : grup.Raporlu ? [30, 60, 90]
            : [10, 15, 30];
        return secenekler[zar.Next(secenekler.Length)];
    }

    private static bool AyniEtkenMadde(UretimIlaci a, UretimIlaci b) =>
        TurkceArama.Katla(a.EtkenMadde) == TurkceArama.Katla(b.EtkenMadde);

    private static ReceteSenaryosu RastgeleHedef(TohumluZar zar)
    {
        var sayi = zar.NextDouble();
        return sayi < 0.65 ? ReceteSenaryosu.Uygun : sayi < 0.83 ? ReceteSenaryosu.SutUyarili : ReceteSenaryosu.Etkilesimli;
    }

    private static KatilimStatusu Statu(TohumluZar zar)
    {
        var sayi = zar.NextDouble();
        return sayi < 0.55 ? KatilimStatusu.Calisan : sayi < 0.9 ? KatilimStatusu.Emekli : KatilimStatusu.Muaf;
    }

    private static UretimHastasi YeniHasta(TohumluZar zar, IReadOnlyList<UretimHastasi> kayitlilar)
    {
        var dolu = kayitlilar.Select(h => TurkceArama.Katla(h.AdSoyad)).ToHashSet();
        string ad;
        do
        {
            ad = $"{Adlar[zar.Next(Adlar.Length)]} {Soyadlar[zar.Next(Soyadlar.Length)]}";
        }
        while (dolu.Contains(TurkceArama.Katla(ad)));
        return new UretimHastasi(Guid.Empty, ad, TcUret(zar));
    }

    public static string TcUret(TohumluZar zar)
    {
        ArgumentNullException.ThrowIfNull(zar);
        var d = new int[11];
        d[0] = 1 + zar.Next(9);
        for (var i = 1; i < 9; i++)
        {
            d[i] = zar.Next(10);
        }
        d[9] = (((d[0] + d[2] + d[4] + d[6] + d[8]) * 7 - (d[1] + d[3] + d[5] + d[7])) % 10 + 10) % 10;
        d[10] = d.Take(10).Sum() % 10;
        return string.Concat(d);
    }

    private static string KardesNumarasi(TohumluZar zar, HashSet<string> kullanilan)
    {
        while (true)
        {
            var aday = new string(Enumerable.Range(0, EReceteBicimi.Uzunluk).Select(_ => NumaraKarakterleri[zar.Next(NumaraKarakterleri.Length)]).ToArray());
            if (EReceteBicimi.UyarMi(aday, out var temiz) && !DemoEReceteleri.Numaralar.Contains(temiz, StringComparer.OrdinalIgnoreCase) && kullanilan.Add(temiz))
            {
                return temiz;
            }
        }
    }

    [GeneratedRegex(@"(\d+)\s*(?:doz|kullanıma hazır enjektör|enjektör|transdermal flaster|flaster)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BirimBicimi();
}
