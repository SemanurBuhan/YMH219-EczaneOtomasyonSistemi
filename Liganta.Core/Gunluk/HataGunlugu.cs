using System.Globalization;
using System.Text;
using Liganta.Core.Zaman;

namespace Liganta.Core.Gunluk;

public sealed class HataGunlugu
{
    private static readonly object DosyaKilidi = new();

    private readonly TimeProvider _saat;

    public HataGunlugu(string klasor, TimeProvider saat)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(klasor);
        Klasor = klasor;
        _saat = saat ?? throw new ArgumentNullException(nameof(saat));
    }

    public string Klasor { get; }

    public static string VarsayilanKlasor() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Liganta", "Gunluk");

    public void Yaz(string kaynak, Exception hata)
    {
        ArgumentNullException.ThrowIfNull(hata);
        var simdi = TurkiyeSaati.SimdiYerel(_saat);
        var metin = new StringBuilder();
        metin.Append(simdi.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))
            .Append(" [").Append(HassasBilgiTemizleyici.Temizle(kaynak)).AppendLine("]");
        var sira = 0;
        for (var ic = hata; ic is not null && sira < 8; ic = ic.InnerException, sira++)
        {
            if (sira > 0)
            {
                metin.Append("  İç hata: ");
            }
            metin.Append(ic.GetType().FullName).Append(": ").AppendLine(HassasBilgiTemizleyici.Temizle(ic.Message));
        }
        if (hata.StackTrace is { } iz)
        {
            metin.AppendLine(HassasBilgiTemizleyici.Temizle(iz));
        }
        metin.AppendLine();
        try
        {
            lock (DosyaKilidi)
            {
                Directory.CreateDirectory(Klasor);
                File.AppendAllText(Path.Combine(Klasor, $"liganta-{simdi:yyyyMMdd}.log"), metin.ToString(), Encoding.UTF8);
            }
        }
        catch (Exception yazmaHatasi) when (yazmaHatasi is IOException or UnauthorizedAccessException or NotSupportedException)
        {
        }
    }
}
