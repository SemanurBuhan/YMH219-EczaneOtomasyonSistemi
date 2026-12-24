using Liganta.Core.Cariler;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Siparisler;
using Liganta.Data.Repolar;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class DemoVeresiyeTestleri : IAsyncLifetime
{
    private readonly PostgreSqlVeritabani _vt;

    public DemoVeresiyeTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await _vt.DemoYukleAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Demo_Hastalari_Kirk_Kisidir_Ve_Bir_Kisminin_Acik_Borcu_Vardir()
    {
        await using var baglam = _vt.YeniBaglam();

        Assert.Equal(40, await baglam.Hastalar.CountAsync());
        Assert.InRange(await baglam.CariHesaplar.CountAsync(h => h.Bakiye > 0), 10, 20);
        Assert.Contains(await baglam.CariHesaplar.ToListAsync(), h => h.Bakiye == 0);
    }

    [Fact]
    public async Task Demo_Borclari_Gercek_Veresiye_Satislarindan_Olusur()
    {
        await using var baglam = _vt.YeniBaglam();
        var hareketler = await baglam.CariHareketler.AsNoTracking().ToListAsync();

        foreach (var hesap in await baglam.CariHesaplar.AsNoTracking().ToListAsync())
        {
            var borclar = hareketler.Where(h => h.CariHesapId == hesap.Id).ToList();
            Assert.Equal(hesap.Bakiye, borclar.Sum(h => h.Tutar));
            Assert.True(hesap.Bakiye <= hesap.KrediLimiti);
            foreach (var borc in borclar)
            {
                Assert.Equal(CariHareketTuru.VeresiyeSatis, borc.Tur);
                var satis = await baglam.Satislar.AsNoTracking().Include(s => s.Odemeler).SingleAsync(s => s.Id == borc.SatisId);
                Assert.Equal(hesap.HastaId, satis.HastaId);
                Assert.Equal(borc.Tutar, satis.Toplam);
                Assert.Equal(OdemeTipi.Veresiye, Assert.Single(satis.Odemeler).OdemeTipi);
            }
        }
    }

    [Fact]
    public async Task Siparis_Onerisi_Demo_Satislarindan_Hesaplanir()
    {
        await using var baglam = _vt.YeniBaglam();
        var servis = new SiparisOnerisiServisi(new StokHiziRepository(baglam), HerkeseIzinVerenYetkiDenetleyici.Ornek, TimeProvider.System);

        var hepsi = await servis.OnerileriGetirAsync(15, false);

        Assert.Equal(await baglam.Urunler.CountAsync(u => u.Aktif), hepsi.Count);
        Assert.Contains(hepsi, o => o.GunlukOrtalama > 0);
        Assert.Contains(hepsi, o => o.SiparisGerekliMi);
    }
}
