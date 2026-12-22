using System.Text.RegularExpressions;
using Liganta.Core.Metin;

namespace Liganta.Core.Asistan;

public static partial class KisiselVeriMaskeleyici
{
    public const string TcYerine = "[TC]";

    public const string TelefonYerine = "[telefon]";

    public const string HastaYerine = "[hasta]";

    [GeneratedRegex(@"(?<!\d)\d{11}(?!\d)")]
    private static partial Regex TcDeseni();

    [GeneratedRegex(@"(?<!\d)(?:\+?90[\s-]?)?0?5\d{2}[\s-]?\d{3}[\s-]?\d{2}[\s-]?\d{2}(?!\d)")]
    private static partial Regex TelefonDeseni();

    public static string Maskele(string? metin, IEnumerable<string>? hastaAdlari = null)
    {
        if (string.IsNullOrEmpty(metin))
        {
            return string.Empty;
        }
        var sonuc = TelefonDeseni().Replace(metin, TelefonYerine);
        sonuc = TcDeseni().Replace(sonuc, TcYerine);
        if (hastaAdlari is null)
        {
            return sonuc;
        }
        foreach (var ad in hastaAdlari.Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()).Distinct().OrderByDescending(a => a.Length))
        {
            var parcalar = ad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            sonuc = AdiMaskele(sonuc, string.Join(' ', parcalar));
            if (parcalar.Length > 2)
            {
                sonuc = AdiMaskele(sonuc, $"{parcalar[0]} {parcalar[^1]}");
            }
        }
        return sonuc;
    }

    private static string AdiMaskele(string metin, string ad)
    {
        var katliMetin = TurkceArama.Katla(metin);
        var katliAd = TurkceArama.Katla(ad);
        if (katliAd.Length == 0 || katliMetin.Length != metin.Length)
        {
            return metin;
        }
        var parcalar = new List<string>();
        var bas = 0;
        var konum = 0;
        while ((konum = katliMetin.IndexOf(katliAd, konum, StringComparison.Ordinal)) >= 0)
        {
            var oncesiHarf = konum > 0 && char.IsLetter(katliMetin[konum - 1]);
            if (oncesiHarf)
            {
                konum += katliAd.Length;
                continue;
            }
            parcalar.Add(metin[bas..konum]);
            parcalar.Add(HastaYerine);
            var son = konum + katliAd.Length;
            while (son < metin.Length && char.IsLetter(metin[son]))
            {
                son++;
            }
            bas = son;
            konum = son;
        }
        if (parcalar.Count == 0)
        {
            return metin;
        }
        parcalar.Add(metin[bas..]);
        return string.Concat(parcalar);
    }
}
