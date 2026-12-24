using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Raporlar;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Raporlar;

public class RaporServisiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);

    private sealed class SahteRaporDeposu : IRaporRepository
    {
        public List<SatisRaporKaydi> Satislar { get; } = [];

        public (DateTime Baslangic, DateTime Bitis) Istenen { get; private set; }

        public Task<IReadOnlyList<SatisRaporKaydi>> TamamlananSatislariGetirAsync(DateTime baslangicUtc, DateTime bitisUtc, CancellationToken iptal = default)
        {
            Istenen = (baslangicUtc, bitisUtc);
            return Task.FromResult<IReadOnlyList<SatisRaporKaydi>>(Satislar.Where(s => s.Tarih >= baslangicUtc && s.Tarih < bitisUtc).ToList());
        }

        public Task<IReadOnlyList<CokSatanUrun>> EnCokSatanlariGetirAsync(DateTime baslangicUtc, DateTime bitisUtc, int enFazla, CancellationToken iptal = default) =>
            Task.FromResult<IReadOnlyList<CokSatanUrun>>([]);
    }

    private readonly SahteRaporDeposu _depo = new();

    private RaporServisi Servis(Rol rol = Rol.Eczaci) =>
        new(_depo, new OturumYetkiDenetleyicisi(KimlikYardimcisi.OturumAc(rol)), new AyarlanabilirSaat(Simdi));

    [Fact]
    public async Task Gunler_Bugunden_Geriye_Satissiz_Gunlerle_Birlikte_Gelir()
    {
        _depo.Satislar.Add(new SatisRaporKaydi(Simdi, true, 100m, 60m, 40m, 0m, 0m));
        _depo.Satislar.Add(new SatisRaporKaydi(Simdi, false, 50.01m, 0m, 0m, 50.01m, 0m));

        var gunler = await Servis().GunlukSatislariGetirAsync(7);

        Assert.Equal(7, gunler.Count);
        Assert.Equal(new DateOnly(2026, 12, 24), gunler[0].Gun);
        Assert.Equal(new DateOnly(2026, 12, 18), gunler[6].Gun);
        Assert.Equal((2, 1, 150.01m, 60m, 40m, 50.01m), (gunler[0].SatisSayisi, gunler[0].ReceteliSayisi, gunler[0].Toplam, gunler[0].Nakit, gunler[0].Kart, gunler[0].Veresiye));
        Assert.Equal(75.01m, gunler[0].Ortalama);
        Assert.Equal(0m, gunler[1].Ortalama);
    }

    [Fact]
    public async Task Gece_Yarisindan_Sonraki_Satis_Turkiye_Gunune_Yazilir()
    {
        _depo.Satislar.Add(new SatisRaporKaydi(new DateTime(2026, 12, 23, 20, 59, 0, DateTimeKind.Utc), false, 10m, 10m, 0m, 0m, 0m));
        _depo.Satislar.Add(new SatisRaporKaydi(new DateTime(2026, 12, 23, 21, 1, 0, DateTimeKind.Utc), false, 20m, 20m, 0m, 0m, 0m));

        var gunler = await Servis().GunlukSatislariGetirAsync(2);

        Assert.Equal(20m, gunler[0].Toplam);
        Assert.Equal(10m, gunler[1].Toplam);
        Assert.Equal(new DateTime(2026, 12, 22, 21, 0, 0, DateTimeKind.Utc), _depo.Istenen.Baslangic);
        Assert.Equal(new DateTime(2026, 12, 24, 21, 0, 0, DateTimeKind.Utc), _depo.Istenen.Bitis);
    }

    [Fact]
    public async Task Raporlari_Muhasebeci_Gorur_Kalfa_Goremez()
    {
        Assert.Single(await Servis(Rol.Muhasebeci).GunlukSatislariGetirAsync(1));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => Servis(Rol.Kalfa).GunlukSatislariGetirAsync(1));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => Servis(Rol.Kalfa).EnCokSatanlariGetirAsync(1));
    }
}
