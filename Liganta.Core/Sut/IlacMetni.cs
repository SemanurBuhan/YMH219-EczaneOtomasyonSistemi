using System.Globalization;
using System.Text.RegularExpressions;

namespace Liganta.Core.Sut;

public static partial class IlacMetni
{
    public static decimal? Miligram(string ilacAdi)
    {
        var eslesme = MiligramBicimi().Match(ilacAdi ?? string.Empty);
        return eslesme.Success ? Sayi(eslesme.Groups[1].Value) : null;
    }

    public static decimal? GunlukBirim(string doz)
    {
        var eslesme = DozBicimi().Match((doz ?? string.Empty).Trim());
        if (!eslesme.Success)
        {
            return null;
        }
        var kez = Sayi(eslesme.Groups[1].Value);
        var miktar = Sayi(eslesme.Groups[2].Value);
        return kez is null || miktar is null ? null : kez * miktar;
    }

    public static int KutudakiAdet(string ilacAdi) => KutudakiAdetiBul(ilacAdi) ?? 1;

    public static int? KutudakiAdetiBul(string? ilacAdi)
    {
        foreach (Match eslesme in AdetBicimi().Matches(ilacAdi ?? string.Empty))
        {
            if (int.TryParse(eslesme.Groups["adet"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var adet) && adet > 0)
            {
                return adet;
            }
        }
        return null;
    }

    private static decimal? Sayi(string metin) =>
        decimal.TryParse(metin.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var sayi) ? sayi : null;

    [GeneratedRegex(@"(\d+(?:[.,]\d+)?)\s*mg\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MiligramBicimi();

    [GeneratedRegex(@"^(\d+(?:[.,]\d+)?)\s*[xX×]\s*(\d+(?:[.,]\d+)?)$", RegexOptions.CultureInvariant)]
    private static partial Regex DozBicimi();

    [GeneratedRegex(@"(?<![\d.,])(?<adet>\d+)(?:\s*'\s*l[iıuü](?![^\W\d_])|\s+(?:(?!(?:mg|mcg|µg|g|ml|iu|ui|ünite|unite)(?![^\W\d_]))[^\W\d_]+[\s-]+){0,3}(?:tablet|tabl|tbl|tb|tab|kapsül|kapsul|kaps|kps|kap|draje|şase|saşe|sase|ampul|amp|flakon|kalem|strip|adet|fitil|supozituvar)(?![^\W\d_]))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AdetBicimi();
}
