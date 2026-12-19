using System.Globalization;
using System.Text;

namespace Liganta.Core.Metin;

public static class TurkceArama
{
    public const string KatlananHarfler = "İIıÇçŞşĞğÜüÖö";

    public const string KatlanmisHarfler = "iiiccssgguuoo";

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static StringComparer Siralayici { get; } = StringComparer.Create(Turkce, ignoreCase: true);

    public static bool Iceriyor(string? metin, string? aranan)
    {
        if (string.IsNullOrWhiteSpace(aranan))
        {
            return true;
        }
        return metin is not null && Katla(metin).Contains(Katla(aranan.Trim()), StringComparison.Ordinal);
    }

    public static string Katla(string metin)
    {
        ArgumentNullException.ThrowIfNull(metin);
        var sonuc = new StringBuilder(metin.Length);
        foreach (var harf in metin)
        {
            var sira = KatlananHarfler.IndexOf(harf);
            sonuc.Append(sira >= 0 ? KatlanmisHarfler[sira] : harf);
        }
        return sonuc.ToString().ToLowerInvariant();
    }
}
