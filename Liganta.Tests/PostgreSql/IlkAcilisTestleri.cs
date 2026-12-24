using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Data.Demo;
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
