using Liganta.Core.DisSistemler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Satislar;

public class SatisMusteriTestleri
{
    private readonly ZamanlayiciliSahteSaat _saat = new(new DateTime(2026, 12, 24, 10, 0, 0));
    private readonly SahteUrunRepository _urunler = new();
    private readonly SahteStokRepository _stok = new();
    private readonly SahteSatisRepository _satislar = new();
    private readonly SatisServisi _servis;

    public SatisMusteriTestleri()
    {
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        var cozucu = new KarekodCozucu();
        _servis = new SatisServisi(_satislar, _urunler, _stok, new SahteKarekodKutuRepository(_stok), new StokServisi(_urunler, _stok, cozucu, _saat),
            cozucu, new PosSimulatoru(new SimulatorAyarlari(), _saat), new OturumYetkiDenetleyicisi(oturum), oturum, _saat, new SahteDenetimKaydedici());
    }

    [Fact]
    public async Task Acik_Satisa_Musteri_Atanir_Ve_Kaldirilir()
    {
        var hasta = Guid.NewGuid();
        var satis = await _servis.YeniSatisBaslatAsync();

        Assert.Equal(hasta, (await _servis.HastaAtaAsync(satis.Id, hasta)).HastaId);
        Assert.Null((await _servis.HastaAtaAsync(satis.Id, null)).HastaId);
    }

    [Fact]
    public async Task Receteli_Satisin_Hastasi_Degistirilemez()
    {
        var satis = await _servis.ReceteliSatisBaslatAsync(Guid.NewGuid(), Guid.NewGuid());

        await Assert.ThrowsAsync<SatisHatasi>(() => _servis.HastaAtaAsync(satis.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task Veresiye_Yazilan_Satisin_Musterisi_Degistirilemez()
    {
        var hasta = Guid.NewGuid();
        var urun = new IlacDisiUrun("Deneme Ürünü", new Barkod("8699504010015"), 100m, 20, 0, UrunKategorisi.Diger);
        _urunler.Urunler.Add(urun);
        _stok.Partiler.Add(new StokPartisi(urun.Id, "L1", new DateOnly(2027, 12, 31), 5, 50m, new DateTime(2026, 1, 1)));
        var satis = await _servis.YeniSatisBaslatAsync(hasta);
        await _servis.UrunEkleAsync(satis.Id, urun.Id);
        satis.OdemeEkle(OdemeTipi.Veresiye, 40m, new DateTime(2026, 12, 24, 10, 1, 0));

        await Assert.ThrowsAsync<SatisHatasi>(() => _servis.HastaAtaAsync(satis.Id, null));
        Assert.Equal(hasta, satis.HastaId);
    }
}
