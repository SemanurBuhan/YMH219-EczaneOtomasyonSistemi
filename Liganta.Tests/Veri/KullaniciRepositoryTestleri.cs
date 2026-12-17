using Liganta.Core.Kimlik;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.Veri;

public class KullaniciRepositoryTestleri : IDisposable
{
    private readonly SqliteBaglami _veri = new();

    public void Dispose() => _veri.Dispose();

    private async Task EkleAsync(Kullanici kullanici)
    {
        await using var baglam = _veri.YeniBaglam();
        var repo = new KullaniciRepository(baglam);
        await repo.EkleAsync(kullanici);
        await repo.KaydetAsync();
    }

    [Fact]
    public async Task F22_Kullanici_Kaydedilir_Ve_Kimlikle_Geri_Okunur()
    {
        var kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "ayse.yilmaz");
        await EkleAsync(kullanici);

        await using var baglam = _veri.YeniBaglam();
        var okunan = await new KullaniciRepository(baglam).GetirAsync(kullanici.Id);

        Assert.NotNull(okunan);
        Assert.Equal("ayse.yilmaz", okunan.KullaniciAdi);
        Assert.Equal(Rol.Kalfa, okunan.Rol);
        Assert.Equal(kullanici.ParolaOzeti, okunan.ParolaOzeti);
        Assert.True(okunan.Aktif);
        Assert.Null(okunan.SonGirisTarihi);
    }

    [Theory]
    [InlineData("AYSE.YILMAZ")]
    [InlineData("Ayse.Yilmaz")]
    [InlineData("  ayse.yilmaz  ")]
    public async Task F22_Buyuk_Harfli_Ya_Da_Bosluklu_Adla_Kullanici_Bulunur(string aranan)
    {
        await EkleAsync(KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "ayse.yilmaz"));

        await using var baglam = _veri.YeniBaglam();
        var bulunan = await new KullaniciRepository(baglam).KullaniciAdiylaBulAsync(aranan);

        Assert.NotNull(bulunan);
        Assert.Equal("ayse.yilmaz", bulunan.KullaniciAdi);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("olmayan.kisi")]
    public async Task F22_Olmayan_Ya_Da_Bos_Adla_Null_Doner(string aranan)
    {
        await EkleAsync(KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "ayse.yilmaz"));

        await using var baglam = _veri.YeniBaglam();

        Assert.Null(await new KullaniciRepository(baglam).KullaniciAdiylaBulAsync(aranan));
    }

    [Fact]
    public async Task F22_Ayni_Kullanici_Adi_Ikinci_Kez_Kaydedilemez()
    {
        await EkleAsync(KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "ayse.yilmaz"));

        await Assert.ThrowsAsync<DbUpdateException>(() => EkleAsync(KimlikYardimcisi.KullaniciOlustur(Rol.Eczaci, "AYSE.YILMAZ")));

        await using var baglam = _veri.YeniBaglam();
        Assert.Equal(1, await baglam.Kullanicilar.CountAsync());
    }

    [Fact]
    public async Task F22_Listele_Ada_Gore_Siralar_Ve_Pasifleri_Istege_Gore_Eler()
    {
        var a = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "kalfa.bir");
        var b = KimlikYardimcisi.KullaniciOlustur(Rol.Eczaci, "eczaci.bir");
        var pasif = KimlikYardimcisi.KullaniciOlustur(Rol.Muhasebeci, "muhasebe.bir");
        pasif.Pasiflestir();
        await EkleAsync(a);
        await EkleAsync(b);
        await EkleAsync(pasif);

        await using var baglam = _veri.YeniBaglam();
        var repo = new KullaniciRepository(baglam);
        var hepsi = await repo.ListeleAsync();
        var aktifler = await repo.ListeleAsync(true);

        Assert.Equal(3, hepsi.Count);
        Assert.Equal(2, aktifler.Count);
        Assert.DoesNotContain(aktifler, k => k.KullaniciAdi == "muhasebe.bir");
    }

    [Fact]
    public async Task F22_Guncelleme_Giris_Tarihi_Pasiflik_Ve_Parola_Ozetini_Kalici_Yazar()
    {
        var kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "ayse.yilmaz");
        await EkleAsync(kullanici);
        var yeniOzet = KimlikYardimcisi.HizliOzetleyici.Ozetle("YeniParola99");
        var zaman = new DateTime(2026, 12, 17, 12, 0, 0);

        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new KullaniciRepository(baglam);
            var okunan = (await repo.KullaniciAdiylaBulAsync("ayse.yilmaz"))!;
            okunan.GirisKaydet(zaman);
            okunan.ParolaDegistir(yeniOzet);
            okunan.Pasiflestir();
            await repo.GuncelleAsync(okunan);
            await repo.KaydetAsync();
        }

        await using var kontrol = _veri.YeniBaglam();
        var sonuc = (await new KullaniciRepository(kontrol).GetirAsync(kullanici.Id))!;
        Assert.Equal(zaman, sonuc.SonGirisTarihi);
        Assert.Equal(yeniOzet, sonuc.ParolaOzeti);
        Assert.False(sonuc.Aktif);
    }

    [Fact]
    public async Task F22_Izlenmeyen_Kullanici_Guncellenebilir()
    {
        var kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "ayse.yilmaz");
        await EkleAsync(kullanici);
        kullanici.AdSoyadDegistir("Ayşe Demir");

        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new KullaniciRepository(baglam);
            await repo.GuncelleAsync(kullanici);
            await repo.KaydetAsync();
        }

        await using var kontrol = _veri.YeniBaglam();
        Assert.Equal("Ayşe Demir", (await new KullaniciRepository(kontrol).GetirAsync(kullanici.Id))!.AdSoyad);
    }

    [Fact]
    public async Task F22_Olmayan_Kimlik_Null_Doner()
    {
        await using var baglam = _veri.YeniBaglam();

        Assert.Null(await new KullaniciRepository(baglam).GetirAsync(Guid.NewGuid()));
    }
}
