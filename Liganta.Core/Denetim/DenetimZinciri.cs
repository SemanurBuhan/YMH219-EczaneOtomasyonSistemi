using System.Globalization;
using System.Text;

namespace Liganta.Core.Denetim;

public static class DenetimZinciri
{
    public const short OzetSurumu = 1;

    public const int OzetUzunlugu = 64;

    public const long IlkSira = 1;

    public static readonly string BaslangicOzeti = new('0', OzetUzunlugu);

    public static string OzetMetni(DenetimKaydi kayit)
    {
        ArgumentNullException.ThrowIfNull(kayit);
        return string.Join('\n',
            kayit.OzetSurumu.ToString(CultureInfo.InvariantCulture),
            kayit.Sira.ToString(CultureInfo.InvariantCulture),
            kayit.OncekiOzet,
            kayit.Id.ToString("D"),
            kayit.Tarih.ToString("yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'", CultureInfo.InvariantCulture),
            kayit.KullaniciId?.ToString("D") ?? "-",
            ((int)kayit.Islem).ToString(CultureInfo.InvariantCulture),
            UzunluklaYaz(kayit.KullaniciAdi),
            UzunluklaYaz(kayit.Aciklama));
    }

    public static DateTime MikrosaniyeyeYuvarla(DateTime zaman) => zaman.AddTicks(-(zaman.Ticks % TimeSpan.TicksPerMicrosecond));

    private static string UzunluklaYaz(string? metin) =>
        metin is null ? "-1:" : string.Create(CultureInfo.InvariantCulture, $"{Encoding.UTF8.GetByteCount(metin)}:{metin}");
}
