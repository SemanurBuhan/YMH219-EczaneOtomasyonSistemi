using System.Globalization;

namespace Liganta.Core.AnaSayfa;

public static class GunSelami
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static string Selam(DateTime zaman) => zaman.Hour switch
    {
        >= 5 and < 12 => "Günaydın",
        >= 12 and < 18 => "İyi günler",
        _ => "İyi akşamlar"
    };

    public static string KisiyeSelam(DateTime zaman, string? adSoyad)
    {
        var ad = IlkAd(adSoyad);
        return ad.Length == 0 ? Selam(zaman) : $"{Selam(zaman)}, {ad}";
    }

    public static string AsistanSelami(DateTime zaman, string? adSoyad) =>
        $"{KisiyeSelam(zaman, adSoyad)}. Size nasıl yardımcı olabilirim?";

    public static string TarihMetni(DateTime zaman) => zaman.ToString("dddd, d MMMM yyyy", Turkce);

    public static string IlkAd(string? adSoyad)
    {
        if (string.IsNullOrWhiteSpace(adSoyad))
        {
            return string.Empty;
        }
        return adSoyad.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
    }
}
