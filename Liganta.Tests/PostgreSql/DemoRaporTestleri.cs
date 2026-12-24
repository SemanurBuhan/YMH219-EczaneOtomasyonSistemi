using Liganta.Core.AnaSayfa;
using Liganta.Core.Cariler;
using Liganta.Core.Hastalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Raporlar;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class DemoRaporTestleri
{
    private readonly PostgreSqlVeritabani _vt;

    public DemoRaporTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    [Fact]
    public async Task Raporlar_Ve_Bekleyen_Isler_Demo_Verisiyle_Tutar()
    {
        await _vt.TemizleAsync();
        await _vt.DemoYukleAsync();
        await using var baglam = _vt.YeniBaglam();
        var servis = new RaporServisi(new RaporRepository(baglam), HerkeseIzinVerenYetkiDenetleyici.Ornek, TimeProvider.System);

        var gunler = await servis.GunlukSatislariGetirAsync(200);
        var cokSatanlar = await servis.EnCokSatanlariGetirAsync(200);

        Assert.Equal(await _vt.TekDegerAsync<decimal>("SELECT sum(toplam) FROM satis.satislar WHERE durum = 'Tamamlandi'"), gunler.Sum(g => g.Toplam));
        Assert.Equal(await _vt.TekDegerAsync<decimal>("SELECT sum(bakiye) FROM cari.hesaplar"), gunler.Sum(g => g.Veresiye));
        Assert.All(gunler, g => Assert.Equal(g.Toplam, g.Nakit + g.Kart + g.Veresiye + g.Kurum));
        Assert.Equal(RaporServisi.EnFazlaUrun, cokSatanlar.Count);
        Assert.Equal(cokSatanlar.OrderByDescending(u => u.Adet).Select(u => u.Adet), cokSatanlar.Select(u => u.Adet));
        Assert.All(cokSatanlar, u => Assert.True(u.Tutar > 0));

        var oturum = KimlikYardimcisi.OturumAc(Rol.Eczaci);
        var yetki = HerkeseIzinVerenYetkiDenetleyici.Ornek;
        var hastalar = new HastaRepository(baglam, new AnahtarsizTcKoruyucu());
        var veresiye = await new AcikVeresiyeIsi(new CariServisi(new CariHesapRepository(baglam), hastalar, new KasaRepository(baglam), yetki, oturum, TimeProvider.System, new SahteDenetimKaydedici())).GetirAsync();
        var ilac = await new BitecekIlacIsi(new KronikIlacServisi(new KronikIlacRepository(baglam), hastalar, new EczaneBilgisiRepository(baglam), yetki, TimeProvider.System, new SahteDenetimKaydedici())).GetirAsync();

        Assert.Equal(await _vt.TekDegerAsync<long>("SELECT count(*) FROM cari.hesaplar WHERE bakiye > 0"), veresiye!.Adet);
        Assert.True(ilac!.Adet > 0);
    }
}
