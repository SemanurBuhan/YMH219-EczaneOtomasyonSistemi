using System.Globalization;
using Liganta.Core.Arayuzler;

namespace Liganta.Core.Denetim;

public sealed class DosyaGunlukOzetDefteri : IGunlukOzetDefteri
{
    private const char Ayirici = ';';

    private const string GunBicimi = "yyyy-MM-dd";

    private readonly string _yol;

    public DosyaGunlukOzetDefteri(string yol)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(yol);
        _yol = yol;
    }

    public async Task EkleAsync(GunlukOzet ozet, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(ozet);
        if (Path.GetDirectoryName(_yol) is { Length: > 0 } klasor)
        {
            Directory.CreateDirectory(klasor);
        }
        var satir = string.Join(Ayirici, ozet.Gun.ToString(GunBicimi, CultureInfo.InvariantCulture), ozet.Sira.ToString(CultureInfo.InvariantCulture), ozet.Ozet, ozet.ZincirBasi);
        await File.AppendAllLinesAsync(_yol, [satir], iptal);
    }

    public async Task<IReadOnlyList<GunlukOzet>> OkuAsync(CancellationToken iptal = default)
    {
        if (!File.Exists(_yol))
        {
            return [];
        }
        var ozetler = new List<GunlukOzet>();
        foreach (var satir in await File.ReadAllLinesAsync(_yol, iptal))
        {
            var parca = satir.Split(Ayirici);
            if (parca.Length == 4
                && DateOnly.TryParseExact(parca[0], GunBicimi, CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun)
                && long.TryParse(parca[1], NumberStyles.None, CultureInfo.InvariantCulture, out var sira))
            {
                ozetler.Add(new GunlukOzet(gun, sira, parca[2], parca[3]));
            }
        }
        return ozetler;
    }
}
