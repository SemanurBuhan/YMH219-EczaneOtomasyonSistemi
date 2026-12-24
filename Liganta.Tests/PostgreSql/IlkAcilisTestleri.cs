using Liganta.Core.AnaSayfa;
using Liganta.Core.Denetim;
using Liganta.Core.Eczane;
using Liganta.Core.Kimlik;
using Liganta.Core.Urunler;
using Liganta.Data.Demo;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class IlkAcilisTestleri : IAsyncLifetime
{
    private static readonly DateTime Simdi = new(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc);

    private readonly PostgreSqlVeritabani _vt;

    public IlkAcilisTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public Task InitializeAsync() => _vt.TemizleAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Ilk_Acilista_Yalnizca_Sut_Kurallari_Yuklenir_Kullanici_Hasta_Ve_Satis_Olmaz()
    {
        await using var baglam = _vt.YeniBaglam();

        await PostgreSqlVeritabani.DemoYukleyici().KurallariYukleAsync(baglam, Simdi);

        Assert.True(await baglam.SutKurallari.AnyAsync());
        Assert.False(await baglam.Kullanicilar.AnyAsync());
        Assert.False(await baglam.Hastalar.AnyAsync());
        Assert.False(await baglam.Urunler.AnyAsync());
        Assert.False(await baglam.Satislar.AnyAsync());
        Assert.False(await baglam.EczaneBilgileri.AnyAsync());
    }

    [Fact]
    public async Task Ornek_Verilerle_Dene_Bos_Veritabaninda_Demo_Kayitlarini_Yukler_Ve_Denetime_Yazar()
    {
        await using var baglam = _vt.YeniBaglam();
        await PostgreSqlVeritabani.DemoYukleyici().KurallariYukleAsync(baglam, Simdi);

        await PostgreSqlVeritabani.DemoYukleyici().OrnekVerilerleBaslatAsync(baglam, Simdi);

        Assert.Equal(3, await baglam.Kullanicilar.CountAsync());
        Assert.True(await baglam.Hastalar.AnyAsync());
        Assert.True(await baglam.Satislar.AnyAsync());
        Assert.True(await baglam.SutKurallari.AnyAsync());
        var kayit = await baglam.DenetimKayitlari.SingleAsync(k => k.Islem == DenetimIslemi.DemoVerisiSifirlandi);
        Assert.Equal(DemoVeriYukleyici.OrnekVeriAciklamasi, kayit.Aciklama);
        Assert.Equal(
            await baglam.KarekodKutulari.LongCountAsync(),
            await _vt.TekDegerAsync<long>("SELECT reltuples::bigint FROM pg_class WHERE oid = 'stok.karekod_kutulari'::regclass"));
    }

    [Fact]
    public async Task Baslangic_Durumu_Bos_Eczanede_Eksik_Ornek_Veride_Tamam_Okunur()
    {
        await using var baglam = _vt.YeniBaglam();
        var depo = new BaslangicDurumuRepository(baglam);

        Assert.Equal(new BaslangicDurumu(false, false, false, false), await depo.DurumGetirAsync());

        await PostgreSqlVeritabani.DemoYukleyici().OrnekVerilerleBaslatAsync(baglam, Simdi);

        Assert.True((await depo.DurumGetirAsync()).SatisVar);
    }

    [Fact]
    public async Task Yeni_Kurulan_Eczaneden_Hazir_Demo_Verisine_Gecilince_Eski_Kayit_Kalmaz()
    {
        await using var baglam = _vt.YeniBaglam();
        await PostgreSqlVeritabani.DemoYukleyici().KurallariYukleAsync(baglam, Simdi);
        baglam.Kullanicilar.Add(new Kullanici("ayse", "Ayşe Yılmaz", Rol.Eczaci, KimlikYardimcisi.HizliOzetleyici.Ozetle("Eczane2026"), Simdi));
        baglam.EczaneBilgileri.Add(new EczaneBilgisi("Yılmaz Eczanesi", "İzmir", "Bornova", Simdi));
        baglam.Urunler.Add(new IlacDisiUrun("Yalnızca bu eczanede", new Barkod("8690000000012"), 10m, 20, 0, UrunKategorisi.Diger));
        await baglam.SaveChangesAsync();

        await PostgreSqlVeritabani.DemoYukleyici().SifirlaAsync(baglam, Simdi, "ayse");

        Assert.Equal(["eczaci", "kalfa", "muhasebeci"], (await baglam.Kullanicilar.Select(k => k.KullaniciAdi).ToListAsync()).Order());
        Assert.Contains("Kapitol", (await baglam.EczaneBilgileri.SingleAsync()).Ad);
        Assert.False(await baglam.Urunler.AnyAsync(u => u.Ad == "Yalnızca bu eczanede"));
        Assert.True(await baglam.SutKurallari.AnyAsync());
        Assert.Equal("ayse", (await baglam.DenetimKayitlari.SingleAsync(k => k.Islem == DenetimIslemi.DemoVerisiSifirlandi)).KullaniciAdi);
    }

    [Fact]
    public async Task Ornek_Veriler_Kurulu_Eczanenin_Kayitlarini_Silemez()
    {
        await using var baglam = _vt.YeniBaglam();
        baglam.Kullanicilar.Add(new Kullanici("ayse", "Ayşe Yılmaz", Rol.Eczaci, KimlikYardimcisi.HizliOzetleyici.Ozetle("Eczane2026"), Simdi));
        await baglam.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => PostgreSqlVeritabani.DemoYukleyici().OrnekVerilerleBaslatAsync(baglam, Simdi));

        Assert.Equal("Ayşe Yılmaz", (await baglam.Kullanicilar.SingleAsync()).AdSoyad);
        Assert.False(await baglam.Urunler.AnyAsync());
    }
}
