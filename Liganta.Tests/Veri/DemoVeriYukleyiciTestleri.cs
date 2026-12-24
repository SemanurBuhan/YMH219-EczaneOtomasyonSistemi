using Liganta.Core.Karekod;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Data.Demo;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.Veri;

public class DemoVeriYukleyiciTestleri : IDisposable
{
    private static readonly DateTime Simdi = new(2026, 12, 16, 10, 0, 0);

    private readonly SqliteBaglami _veri = new();

    public void Dispose() => _veri.Dispose();

    private async Task<bool> YukleAsync()
    {
        await using var baglam = _veri.YeniBaglam();
        return await new DemoVeriYukleyici().YukleAsync(baglam, Simdi);
    }

    [Fact]
    public async Task F12_Yukleme_True_Doner_Urun_Parti_Ve_Kutu_Uretir()
    {
        var sonuc = await YukleAsync();

        await using var baglam = _veri.YeniBaglam();
        Assert.True(sonuc);
        Assert.True(await baglam.Urunler.CountAsync() > 0);
        Assert.True(await baglam.StokPartileri.CountAsync() > 0);
        Assert.True(await baglam.KarekodKutulari.CountAsync() > 0);
        Assert.True(await baglam.StokHareketleri.CountAsync() > 0);
        Assert.True(await baglam.Urunler.OfType<Ilac>().AnyAsync());
        Assert.True(await baglam.Urunler.OfType<IlacDisiUrun>().AnyAsync());
    }

    [Fact]
    public async Task F12_Ikinci_Cagri_False_Doner_Ve_Sayilari_Degistirmez()
    {
        await YukleAsync();
        int urunSayisi, partiSayisi, kutuSayisi;
        await using (var baglam = _veri.YeniBaglam())
        {
            urunSayisi = await baglam.Urunler.CountAsync();
            partiSayisi = await baglam.StokPartileri.CountAsync();
            kutuSayisi = await baglam.KarekodKutulari.CountAsync();
        }

        var ikinci = await YukleAsync();

        await using var kontrol = _veri.YeniBaglam();
        Assert.False(ikinci);
        Assert.Equal(urunSayisi, await kontrol.Urunler.CountAsync());
        Assert.Equal(partiSayisi, await kontrol.StokPartileri.CountAsync());
        Assert.Equal(kutuSayisi, await kontrol.KarekodKutulari.CountAsync());
    }

    [Fact]
    public async Task F12_Tum_Barkodlar_Gecerli_Ve_Benzersizdir()
    {
        await YukleAsync();

        await using var baglam = _veri.YeniBaglam();
        var barkodlar = (await baglam.Urunler.ToListAsync()).Select(u => u.Barkod.Deger).ToList();

        Assert.All(barkodlar, b => Assert.True(Barkod.GecerliMi(b)));
        Assert.Equal(barkodlar.Count, barkodlar.Distinct().Count());
    }

    [Fact]
    public async Task F12_Her_Ilac_Kutusu_Icin_Parti_Vardir_Ve_Kutu_Sayisi_Parti_Miktarina_Esittir()
    {
        await YukleAsync();

        await using var baglam = _veri.YeniBaglam();
        var repo = new StokRepository(baglam);
        var ilaclar = await baglam.Urunler.OfType<Ilac>().ToListAsync();
        foreach (var ilac in ilaclar)
        {
            foreach (var parti in await repo.UrununPartileriniGetirAsync(ilac.Id, false))
            {
                var kutular = await repo.PartininKutulariniGetirAsync(parti.Id);
                Assert.Equal(parti.Miktar, kutular.Count(k => k.StoktaMi));
            }
        }
    }

    [Fact]
    public async Task F12_Miadi_Yaklasan_Ve_Kritik_Stokta_En_Az_Birer_Urun_Vardir()
    {
        await YukleAsync();

        await using var baglam = _veri.YeniBaglam();
        var servis = new StokServisi(new UrunRepository(baglam), new StokRepository(baglam), new KarekodCozucu(), new SabitSaat(Simdi));

        var yaklasanlar = await servis.MiadiYaklasanlarAsync(90);
        var kritikler = await servis.KritikStoktakilerAsync();

        Assert.NotEmpty(yaklasanlar);
        Assert.NotEmpty(kritikler);
        Assert.All(kritikler, k => Assert.True(k.MevcutMiktar < k.KritikStokSeviyesi));
    }

    [Fact]
    public async Task F12_Hicbir_Parti_Miadi_Gecmis_Olarak_Yuklenmez()
    {
        await YukleAsync();

        await using var baglam = _veri.YeniBaglam();
        var bugun = DateOnly.FromDateTime(Simdi);
        var partiler = await baglam.StokPartileri.ToListAsync();

        Assert.All(partiler, p => Assert.False(p.MiadiDolmusMu(bugun)));
    }

    [Fact]
    public async Task F12_Ayni_Tohumla_Iki_Ayri_Baglamda_Ayni_Barkodlar_Uretilir()
    {
        using var ikinciVeri = new SqliteBaglami();
        await YukleAsync();
        await using (var baglam = ikinciVeri.YeniBaglam())
        {
            await new DemoVeriYukleyici().YukleAsync(baglam, Simdi);
        }

        await using var birinci = _veri.YeniBaglam();
        await using var ikinci = ikinciVeri.YeniBaglam();
        var birinciBarkodlar = (await birinci.Urunler.ToListAsync()).Select(u => u.Barkod.Deger).Order().ToList();
        var ikinciBarkodlar = (await ikinci.Urunler.ToListAsync()).Select(u => u.Barkod.Deger).Order().ToList();

        Assert.Equal(birinciBarkodlar, ikinciBarkodlar);
    }

    [Fact]
    public async Task F12_Yukleyici_Null_Baglamla_ArgumentNullException_Verir()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => new DemoVeriYukleyici().YukleAsync(null!, Simdi));
    }
}
