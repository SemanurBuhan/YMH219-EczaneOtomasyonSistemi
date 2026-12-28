using System.Globalization;
using System.Text.RegularExpressions;

namespace Liganta.Core.Asistan;

public sealed record YerelSorguEslesmesi(SorguIstegi Istek, bool Kesin);

public static partial class YerelSorguEslestirici
{
    private static readonly string[] SoruKokleri = ["kac", "ne kadar", "toplam", "hangi", "var mi", "listele", "goster", "sayisi", "nedir", "durum", "kaldi"];

    private static readonly string[] SutDegisimKokleri = ["guncel", "degis", "yeni", "duyuru", "yayim", "yayin", "cikti", "cikan", "cikmis", "geldi", "gelen", "gelmis", "bekleyen", "resmi gazete"];

    private static readonly string[] SutDisiKokler = ["uyari", "recete", "kesinti"];

    private static readonly string[] YalinTanimKokleri = ["nedir", "ne demek", "anlami", "acilim", "ne ise yar"];

    private static readonly HashSet<string> TamDurakKelimeleri = new(StringComparer.Ordinal)
    {
        "kac", "var", "mi", "mu", "ne", "kadar", "tane", "adet", "biz", "bizde", "su", "an", "de", "da", "nedir", "bak", "bakar",
        "misin", "ver", "soyle", "peki", "onun", "bunun", "ve", "ile", "icin", "the", "kac", "en", "simdi", "bugun", "acaba"
    };

    private static readonly string[] OnekDurakKelimeleri = ["stok", "stog", "kutu", "elim", "kald", "durum", "miktar", "ilac", "urun", "sayi", "lutfen", "eczane", "rafta", "depo"];

    [GeneratedRegex(@"['’`]\p{L}*")]
    private static partial Regex EkDeseni();

    [GeneratedRegex(@"(?<sayi>\d{1,3})\s*gun")]
    private static partial Regex GunDeseni();

    public static YerelSorguEslesmesi? Eslestir(string? soru)
    {
        var duz = AsistanMetni.Duzle(soru);
        if (duz.Length == 0)
        {
            return null;
        }
        bool Var(params string[] kokler) => AsistanMetni.HerhangiKokVarMi(duz, kokler);
        if (SutDegisikligiMi(duz, soru))
        {
            return new YerelSorguEslesmesi(
                new SorguIstegi(HazirSorgu.SutDegisiklikleri),
                !AsistanMetni.NasilSorusuMu(duz) && !Var(YalinTanimKokleri));
        }
        if (BaglantiSorusu.Eslestir(soru) is { } baglanti)
        {
            return new YerelSorguEslesmesi(baglanti, true);
        }
        var soruMu = Var(SoruKokleri) || (soru?.Contains('?', StringComparison.Ordinal) ?? false);
        var gun = DonemGunu(duz);
        var adaylar = new List<SorguIstegi>();

        if (Var("kritik", "tuken", "azalan"))
        {
            adaylar.Add(new SorguIstegi(HazirSorgu.KritikStok));
        }
        if (Var("miad", "son kullanma", "skt"))
        {
            adaylar.Add(new SorguIstegi(HazirSorgu.MiadiYaklasan, Gun: gun is > 1 ? gun : null));
        }
        if (Var("en cok sat", "en fazla sat", "cok satan", "en cok satil"))
        {
            adaylar.Add(new SorguIstegi(HazirSorgu.EnCokSatanlar, Gun: gun));
        }
        else if (Var("satis", "sattik", "satildi", "satmisiz", "ciro", "hasilat", "kazanc"))
        {
            adaylar.Add(gun is null or 1
                ? new SorguIstegi(HazirSorgu.BugunkuSatis)
                : new SorguIstegi(HazirSorgu.DonemSatisi, Gun: gun));
        }
        if (Var("giden kutu", "bekleyen recete", "gonderilmeyi bekle"))
        {
            adaylar.Add(new SorguIstegi(HazirSorgu.GidenKutusu));
        }
        else if (Var("recete") && Var("kac", "sayisi", "toplam"))
        {
            adaylar.Add(new SorguIstegi(HazirSorgu.ReceteSayisi, Gun: gun));
        }
        if (Var("veresiye", "alacak") && Var("toplam", "kac", "ne kadar", "borc"))
        {
            adaylar.Add(new SorguIstegi(HazirSorgu.VeresiyeToplami));
        }
        else if (Var("hasta") && Var("kac", "sayisi"))
        {
            adaylar.Add(new SorguIstegi(HazirSorgu.HastaSayisi));
        }
        if (adaylar.Count == 0 && Var("stok", "stog", "kac kutu", "kutu var", "kutu kal", "elimizde"))
        {
            var urun = UrunAdiCikar(soru);
            adaylar.Add(new SorguIstegi(HazirSorgu.StokDurumu, Urun: urun.Length == 0 ? null : urun));
        }

        if (adaylar.Count == 0)
        {
            return null;
        }
        var istek = adaylar[0];
        var kesin = adaylar.Count == 1
            && soruMu
            && !AsistanMetni.NasilSorusuMu(duz)
            && (istek.Sorgu != HazirSorgu.StokDurumu || istek.Urun is not null);
        return new YerelSorguEslesmesi(istek, kesin);
    }

    private static bool SutDegisikligiMi(string duz, string? soru)
    {
        bool Var(params string[] kokler) => AsistanMetni.HerhangiKokVarMi(duz, kokler);
        if (Var(SutDisiKokler))
        {
            return false;
        }
        return EczaneSozlugu.Bul(soru).Any(m => m.Terim == EczaneSozlugu.SutTerimi)
            ? Var(SutDegisimKokleri)
            : Var("sgk", "resmi gazete") && Var("duyuru", "yayim", "yayin");
    }

    public static string UrunAdiCikar(string? soru)
    {
        if (string.IsNullOrWhiteSpace(soru))
        {
            return string.Empty;
        }
        var eksiz = EkDeseni().Replace(soru, string.Empty);
        var kelimeler = Regex.Split(eksiz, @"[^\p{L}\p{Nd}]+")
            .Where(k => k.Length > 0)
            .Where(k =>
            {
                var duz = AsistanMetni.Duzle(k);
                return duz.Length > 0
                    && !TamDurakKelimeleri.Contains(duz)
                    && !OnekDurakKelimeleri.Any(o => duz.StartsWith(o, StringComparison.Ordinal));
            });
        return string.Join(' ', kelimeler).Trim();
    }

    public static int? DonemGunu(string duzMetin)
    {
        ArgumentNullException.ThrowIfNull(duzMetin);
        var eslesme = GunDeseni().Match(duzMetin);
        if (eslesme.Success && int.TryParse(eslesme.Groups["sayi"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var sayi) && sayi > 0)
        {
            return Math.Min(sayi, SorguIstegi.EnFazlaGun);
        }
        if (AsistanMetni.KokVarMi(duzMetin, "bugun"))
        {
            return 1;
        }
        if (AsistanMetni.HerhangiKokVarMi(duzMetin, ["bu hafta", "haftalik", "son hafta", "gecen hafta"]))
        {
            return 7;
        }
        if (AsistanMetni.HerhangiKokVarMi(duzMetin, ["bu ay", "aylik", "son ay", "gecen ay", "son bir ay"]))
        {
            return 30;
        }
        if (AsistanMetni.HerhangiKokVarMi(duzMetin, ["bu yil", "yillik", "son yil"]))
        {
            return 365;
        }
        return null;
    }
}
