using System.Globalization;
using Liganta.Core.Arayuzler;

namespace Liganta.Core.DisSistemler;

public sealed class PosSimulatoru : IPosServisi
{
    public const string VarsayilanCihazAdi = "Beko 360-TR";

    public const string RetNedeni = "bankadan onay gelmedi (yetersiz bakiye)";

    private readonly ISimulatorAyarlari _ayarlar;
    private readonly TimeProvider _saat;

    public PosSimulatoru(ISimulatorAyarlari ayarlar, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        ArgumentNullException.ThrowIfNull(saat);
        _ayarlar = ayarlar;
        _saat = saat;
    }

    public string CihazAdi => VarsayilanCihazAdi;

    public async Task<PosSonucu> OdemeCekAsync(PosIstegi istek, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(istek);
        var durum = _ayarlar.DurumGetir(DisSistemTuru.Pos);

        if (durum == SimulatorDurumu.Kilitlenme)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, _saat, iptal);
        }

        var gecikme = _ayarlar.YanitGecikmesi;
        if (gecikme > TimeSpan.Zero)
        {
            await Task.Delay(gecikme, _saat, iptal);
        }

        return durum switch
        {
            SimulatorDurumu.Onay => PosSonucu.Onaylandi(OnayKoduUret(), istek.Tutar),
            SimulatorDurumu.Ret => PosSonucu.Reddedildi(RetNedeni),
            _ => throw new PosBaglantiHatasi($"{CihazAdi} bağlantısı koptu.")
        };
    }

    private static string OnayKoduUret() => Random.Shared.Next(100_000, 1_000_000).ToString(CultureInfo.InvariantCulture);
}
