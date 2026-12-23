using Liganta.Core.Arayuzler;
using Liganta.Core.Its;

namespace Liganta.Core.DisSistemler;

public sealed class ItsSimulatoru : IItsServisi
{
    public const string RetNedeni = "İTS işlemi reddetti (eczane yetkisi doğrulanamadı).";

    private readonly IItsSimulatorDeposu _depo;
    private readonly ISimulatorAyarlari _ayarlar;
    private readonly TimeProvider _saat;

    public ItsSimulatoru(IItsSimulatorDeposu depo, ISimulatorAyarlari ayarlar, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(depo);
        ArgumentNullException.ThrowIfNull(ayarlar);
        ArgumentNullException.ThrowIfNull(saat);
        _depo = depo;
        _ayarlar = ayarlar;
        _saat = saat;
    }

    public string SistemAdi => "İTS";

    public async Task<IReadOnlyList<ItsKutuKaydi>> EczaneKutulariniGetirAsync(CancellationToken iptal = default)
    {
        if (await YanitlaAsync(iptal) == SimulatorDurumu.Ret)
        {
            throw new ItsBaglantiHatasi(RetNedeni);
        }
        return await _depo.KutulariGetirAsync(iptal);
    }

    public async Task<ItsBildirimYaniti> BildirAsync(ItsBildirimIstegi istek, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(istek);
        if (await YanitlaAsync(iptal) == SimulatorDurumu.Ret)
        {
            return new ItsBildirimYaniti(false, RetNedeni);
        }
        var durum = istek.Tur switch
        {
            ItsBildirimTuru.Alim => ItsKutuDurumu.Eczanede,
            ItsBildirimTuru.Satis => ItsKutuDurumu.Satildi,
            ItsBildirimTuru.Deaktivasyon => ItsKutuDurumu.Deaktif,
            _ => throw new ArgumentOutOfRangeException(nameof(istek), istek.Tur, "Tanımsız İTS bildirimi.")
        };
        await _depo.YazAsync(new ItsKutuKaydi(istek.Gtin, istek.SeriNo, istek.PartiNo, istek.SonKullanmaTarihi, durum), iptal);
        return new ItsBildirimYaniti(true, "İTS bildirimi aldı.");
    }

    private async Task<SimulatorDurumu> YanitlaAsync(CancellationToken iptal)
    {
        var durum = _ayarlar.DurumGetir(DisSistemTuru.Its);
        if (durum == SimulatorDurumu.Kilitlenme)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, _saat, iptal);
        }
        if (_ayarlar.YanitGecikmesi is var gecikme && gecikme > TimeSpan.Zero)
        {
            await Task.Delay(gecikme, _saat, iptal);
        }
        return durum is SimulatorDurumu.Onay or SimulatorDurumu.Ret
            ? durum
            : throw new ItsBaglantiHatasi("İTS bağlantısı kurulamadı.");
    }
}
