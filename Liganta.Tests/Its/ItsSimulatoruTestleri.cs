using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler;
using Liganta.Core.Its;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Its;

public sealed class ItsSimulatoruTestleri
{
    private static readonly ItsBildirimIstegi Satis = new(ItsBildirimTuru.Satis, "08699504010015", "S1", "L1", new DateOnly(2028, 6, 30));

    private readonly BellekDeposu _depo = new();
    private readonly SimulatorAyarlari _ayarlar = new() { YanitGecikmesi = TimeSpan.Zero };

    private sealed class BellekDeposu : IItsSimulatorDeposu
    {
        public Dictionary<(string, string), ItsKutuKaydi> Kutular { get; } = [];

        public Task<IReadOnlyList<ItsKutuKaydi>> KutulariGetirAsync(CancellationToken iptal = default) =>
            Task.FromResult<IReadOnlyList<ItsKutuKaydi>>(Kutular.Values.ToList());

        public Task YazAsync(ItsKutuKaydi kayit, CancellationToken iptal = default)
        {
            Kutular[(kayit.Gtin, kayit.SeriNo)] = kayit;
            return Task.CompletedTask;
        }
    }

    private ItsSimulatoru Simulator(TimeProvider? saat = null) => new(_depo, _ayarlar, saat ?? TimeProvider.System);

    [Theory]
    [InlineData(ItsBildirimTuru.Alim, ItsKutuDurumu.Eczanede)]
    [InlineData(ItsBildirimTuru.Satis, ItsKutuDurumu.Satildi)]
    [InlineData(ItsBildirimTuru.Deaktivasyon, ItsKutuDurumu.Deaktif)]
    public async Task Bildirim_Kutunun_Its_Durumunu_Degistirir(ItsBildirimTuru tur, ItsKutuDurumu beklenen)
    {
        var yanit = await Simulator().BildirAsync(Satis with { Tur = tur });

        Assert.True(yanit.KabulEdildi);
        Assert.Equal(beklenen, Assert.Single(_depo.Kutular.Values).Durum);
    }

    [Fact]
    public async Task Ret_Durumunda_Kayit_Degismez()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Its, SimulatorDurumu.Ret);

        var yanit = await Simulator().BildirAsync(Satis);

        Assert.False(yanit.KabulEdildi);
        Assert.Empty(_depo.Kutular);
        await Assert.ThrowsAsync<ItsBaglantiHatasi>(() => Simulator().EczaneKutulariniGetirAsync());
    }

    [Fact]
    public async Task Cokus_Durumunda_Baglanti_Hatasi_Verir()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Its, SimulatorDurumu.Cokus);

        await Assert.ThrowsAsync<ItsBaglantiHatasi>(() => Simulator().BildirAsync(Satis));
    }

    [Fact]
    public async Task Kilitlenince_Zaman_Asimi_Baglanti_Hatasina_Cevrilir()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Its, SimulatorDurumu.Kilitlenme);
        var servis = new ZamanAsimliItsServisi(Simulator(), TimeProvider.System, TimeSpan.FromMilliseconds(50));

        var hata = await Assert.ThrowsAsync<ItsBaglantiHatasi>(() => servis.EczaneKutulariniGetirAsync());

        Assert.Contains("yanıt vermedi", hata.Message);
    }

    [Fact]
    public async Task Ekran_Kapaninca_Iptal_Zaman_Asimi_Sayilmaz()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Its, SimulatorDurumu.Kilitlenme);
        var servis = new ZamanAsimliItsServisi(Simulator(), TimeProvider.System, TimeSpan.FromMinutes(1));
        using var iptal = new CancellationTokenSource(TimeSpan.FromMilliseconds(30));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => servis.BildirAsync(Satis, iptal.Token));
    }
}
