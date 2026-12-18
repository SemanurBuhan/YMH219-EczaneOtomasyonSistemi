using System.Text.RegularExpressions;

namespace Liganta.Core.Gunluk;

public static partial class HassasBilgiTemizleyici
{
    public const string Maske = "***";

    public static string Temizle(string? metin)
    {
        if (string.IsNullOrEmpty(metin))
        {
            return string.Empty;
        }
        var sonuc = BaglantiAnahtari().Replace(metin, m => $"{m.Groups["anahtar"].Value}={Maske}");
        sonuc = ParolaIfadesi().Replace(sonuc, m => $"{m.Groups["anahtar"].Value}{m.Groups["ayirici"].Value}{Maske}");
        sonuc = EPosta().Replace(sonuc, Maske);
        sonuc = Telefon().Replace(sonuc, Maske);
        sonuc = TcKimlik().Replace(sonuc, Maske);
        return sonuc;
    }

    [GeneratedRegex(@"(?<anahtar>\b(?:Host|Server|Data Source|Port|Database|Initial Catalog|Username|User Id|User ID|UserName|Uid|Password|Pwd)\b)\s*=\s*[^;\r\n]*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BaglantiAnahtari();

    [GeneratedRegex(@"(?<anahtar>\b(?:password|parola|şifre|sifre|pwd)\b)(?<ayirici>\s*[:=]\s*)\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ParolaIfadesi();

    [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex EPosta();

    [GeneratedRegex(@"(?<!\d)(?:\+90\s?|0)?5\d{2}[\s\-]?\d{3}[\s\-]?\d{2}[\s\-]?\d{2}(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex Telefon();

    [GeneratedRegex(@"(?<!\d)[1-9]\d{10}(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex TcKimlik();
}
