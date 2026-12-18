using System.Globalization;

namespace Liganta.Core.Metin;

public static class TurkceArama
{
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
        return metin.Replace('İ', 'i').Replace('I', 'i').Replace('ı', 'i').ToLower(Turkce);
    }
}
