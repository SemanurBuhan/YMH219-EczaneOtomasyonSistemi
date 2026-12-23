using System.Globalization;

namespace Liganta.Data.YerelSunucu;

public sealed record SunucuKilidi(int IslemNo, int Port)
{
    public const string DosyaAdi = "postmaster.pid";

    public static SunucuKilidi? Oku(IReadOnlyList<string> satirlar)
    {
        ArgumentNullException.ThrowIfNull(satirlar);
        if (satirlar.Count < 4
            || !int.TryParse(satirlar[0].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var islemNo)
            || !int.TryParse(satirlar[3].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var port)
            || islemNo <= 0
            || port is <= 0 or > 65535)
        {
            return null;
        }
        return new SunucuKilidi(islemNo, port);
    }
}
