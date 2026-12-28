using System.Globalization;
using System.Text.RegularExpressions;

namespace Liganta.Core.Asistan;

public static partial class SutOzetDenetleyici
{
    public const int EnFazlaCumle = 2;

    public const int EnFazlaUzunluk = 320;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly string[] Aylar = ["ocak", "şubat", "mart", "nisan", "mayıs", "haziran", "temmuz", "ağustos", "eylül", "ekim", "kasım", "aralık"];

    private static readonly Dictionary<string, int> YaziylaSayilar = new(StringComparer.Ordinal)
    {
        ["iki"] = 2, ["üç"] = 3, ["dört"] = 4, ["beş"] = 5, ["altı"] = 6, ["yedi"] = 7, ["sekiz"] = 8, ["dokuz"] = 9,
        ["on"] = 10, ["yirmi"] = 20, ["otuz"] = 30, ["kırk"] = 40, ["elli"] = 50, ["altmış"] = 60, ["yetmiş"] = 70,
        ["seksen"] = 80, ["doksan"] = 90, ["yüz"] = 100, ["bin"] = 1000
    };

    private static readonly HashSet<string> Kisaltmalar = new(StringComparer.Ordinal) { "dr", "prof", "doç", "uzm", "vb", "vs", "bkz", "md", "no" };

    [GeneratedRegex(@"\d+(?:[.,:/]\d+)*")]
    private static partial Regex SayiDeseni();

    [GeneratedRegex(@"(?<gun>\d{1,2})\s+(?<ay>\p{L}+)(?:\s+(?<yil>\d{4}))?")]
    private static partial Regex TarihDeseni();

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex KelimeDeseni();

    [GeneratedRegex(@"\s+")]
    private static partial Regex BoslukDeseni();

    [GeneratedRegex(@"^(?<kok>\p{L}+?)(?:[ıiuü]?nc[ıiuü])$")]
    private static partial Regex SiraEkiDeseni();

    public static string? Denetle(string? ozet, string kaynak)
    {
        ArgumentNullException.ThrowIfNull(kaynak);
        var temiz = Temizle(ozet);
        if (temiz.Length == 0 || temiz.Contains('{', StringComparison.Ordinal))
        {
            return null;
        }
        var kisa = string.Join(' ', Cumleler(temiz).Take(EnFazlaCumle));
        return kisa.Length is > 0 and <= EnFazlaUzunluk && SayilarKaynaktaMi(kisa, kaynak) ? kisa : null;
    }

    public static bool SayilarKaynaktaMi(string ozet, string kaynak)
    {
        ArgumentNullException.ThrowIfNull(ozet);
        ArgumentNullException.ThrowIfNull(kaynak);
        var sayilar = SayiDeseni().Matches(kaynak).Select(m => m.Value).ToHashSet(StringComparer.Ordinal);
        if (SayiDeseni().Matches(ozet).Any(m => !sayilar.Contains(m.Value)))
        {
            return false;
        }
        var kucukOzet = Kucult(ozet);
        var kucukKaynak = Kucult(kaynak);
        foreach (Match tarih in TarihDeseni().Matches(kucukOzet))
        {
            if (AyMi(tarih.Groups["ay"].Value) is { } ay)
            {
                var beklenen = tarih.Groups["yil"].Success ? $"{tarih.Groups["gun"].Value} {ay} {tarih.Groups["yil"].Value}" : $"{tarih.Groups["gun"].Value} {ay}";
                if (!Regex.IsMatch(kucukKaynak, @"(?<!\d)" + Regex.Escape(beklenen)))
                {
                    return false;
                }
            }
        }
        var kaynakKelimeleri = KelimeDeseni().Matches(kucukKaynak).Select(m => m.Value).ToList();
        foreach (Match kelime in KelimeDeseni().Matches(kucukOzet))
        {
            if (AyMi(kelime.Value) is { } ay && !kaynakKelimeleri.Any(k => AyMi(k) == ay))
            {
                return false;
            }
            if (YaziylaSayi(kelime.Value) is { } sayi
                && !sayilar.Contains(sayi.ToString(CultureInfo.InvariantCulture))
                && !kaynakKelimeleri.Any(k => YaziylaSayi(k) == sayi))
            {
                return false;
            }
        }
        return true;
    }

    private static string Temizle(string? ozet)
    {
        var duz = BoslukDeseni().Replace((ozet ?? string.Empty).Replace("*", string.Empty, StringComparison.Ordinal), " ");
        return duz.Trim(' ', '-', '•', '"', '“', '”', '`');
    }

    private static string Kucult(string metin) => BoslukDeseni().Replace(metin.ToLower(Turkce), " ");

    private static string? AyMi(string kelime) => Array.Find(Aylar, a => a == kelime);

    private static int? YaziylaSayi(string kelime)
    {
        if (YaziylaSayilar.TryGetValue(kelime, out var sayi))
        {
            return sayi;
        }
        var sira = SiraEkiDeseni().Match(kelime);
        if (!sira.Success)
        {
            return null;
        }
        var kok = sira.Groups["kok"].Value;
        return kok == "dörd" ? 4 : YaziylaSayilar.TryGetValue(kok, out var siraSayisi) ? siraSayisi : null;
    }

    private static List<string> Cumleler(string metin)
    {
        var cumleler = new List<string>();
        var bas = 0;
        for (var i = 0; i < metin.Length - 2; i++)
        {
            if (metin[i] is '.' or '!' or '?' && metin[i + 1] == ' ' && !char.IsLower(metin[i + 2]) && !KisaltmaMi(metin, bas, i))
            {
                cumleler.Add(metin[bas..(i + 1)]);
                bas = i + 2;
            }
        }
        cumleler.Add(metin[bas..]);
        return cumleler;
    }

    private static bool KisaltmaMi(string metin, int bas, int nokta)
    {
        if (metin[nokta] != '.' || nokta == bas)
        {
            return false;
        }
        var kelimeBasi = metin.LastIndexOf(' ', nokta - 1, nokta - bas) + 1;
        var kelime = metin[Math.Max(bas, kelimeBasi)..nokta];
        return Kisaltmalar.Contains(kelime.ToLower(Turkce)) || (kelime.Length <= 3 && kelime.All(char.IsDigit));
    }
}
