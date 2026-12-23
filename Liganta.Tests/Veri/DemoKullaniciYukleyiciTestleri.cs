using Liganta.Core.Kimlik;
using Liganta.Data.Demo;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.Veri;

public class DemoKullaniciYukleyiciTestleri : IDisposable
{
    private static readonly DateTime Simdi = new(2026, 12, 17, 10, 0, 0);

    private readonly SqliteBaglami _veri = new();

    public void Dispose() => _veri.Dispose();

    private async Task<bool> KullanicilariYukleAsync()
    {
        await using var baglam = _veri.YeniBaglam();
        return await new DemoVeriYukleyici(KimlikYardimcisi.HizliOzetleyici).KullanicilariYukleAsync(baglam, Simdi);
    }

    [Fact]
    public async Task F22_Uc_Demo_Kullanicisi_Eklenir_Roller_Dogrudur()
    {
        var sonuc = await KullanicilariYukleAsync();

        await using var baglam = _veri.YeniBaglam();
        var kullanicilar = await new KullaniciRepository(baglam).ListeleAsync();
        Assert.True(sonuc);
        Assert.Equal(3, kullanicilar.Count);
        Assert.Equal(Rol.Eczaci, kullanicilar.Single(k => k.KullaniciAdi == "eczaci").Rol);
        Assert.Equal(Rol.Kalfa, kullanicilar.Single(k => k.KullaniciAdi == "kalfa").Rol);
        Assert.Equal(Rol.Muhasebeci, kullanicilar.Single(k => k.KullaniciAdi == "muhasebeci").Rol);
        Assert.All(kullanicilar, k => Assert.True(k.Aktif));
        Assert.All(kullanicilar, k => Assert.Equal(Simdi, k.OlusturmaTarihi));
    }

    [Fact]
    public void F22_Demo_Hesaplari_Uc_Farkli_Rol_Ve_Parola_Kuralina_Uygun_Parola_Icerir()
    {
        Assert.Equal(3, DemoVeriYukleyici.DemoHesaplari.Count);
        Assert.Equal(3, DemoVeriYukleyici.DemoHesaplari.Select(h => h.Rol).Distinct().Count());
        Assert.All(DemoVeriYukleyici.DemoHesaplari, h => Assert.True(ParolaKurali.UygunMu(h.Parola)));
    }

    [Fact]
    public async Task F22_Parolalar_Ozetli_Saklanir_Duz_Parola_Veritabaninda_Yoktur()
    {
        await KullanicilariYukleAsync();

        await using var baglam = _veri.YeniBaglam();
        var kullanicilar = await baglam.Kullanicilar.ToListAsync();
        foreach (var hesap in DemoVeriYukleyici.DemoHesaplari)
        {
            var kullanici = kullanicilar.Single(k => k.KullaniciAdi == hesap.KullaniciAdi);
            Assert.True(Pbkdf2ParolaOzetleyici.BicimGecerliMi(kullanici.ParolaOzeti));
            Assert.DoesNotContain(hesap.Parola, kullanici.ParolaOzeti);
            Assert.NotEqual(hesap.Parola, kullanici.ParolaOzeti);
        }
    }

    [Fact]
    public async Task F22_Demo_Hesaplariyla_Giris_Yapilabilir_Ve_Rol_Yetkileri_Gelir()
    {
        await KullanicilariYukleAsync();

        foreach (var hesap in DemoVeriYukleyici.DemoHesaplari)
        {
            await using var baglam = _veri.YeniBaglam();
            var oturum = new OturumYoneticisi();
            var servis = new GirisServisi(new KullaniciRepository(baglam), KimlikYardimcisi.HizliOzetleyici, oturum, new SabitSaat(Simdi));

            var sonuc = await servis.GirisYapAsync(hesap.KullaniciAdi, hesap.Parola);

            Assert.True(sonuc.Basarili, hesap.KullaniciAdi);
            Assert.Equal(hesap.Rol, oturum.Rol);
            Assert.Equal(hesap.AdSoyad, oturum.AdSoyad);
        }

        await using var kontrol = _veri.YeniBaglam();
        Assert.All(await kontrol.Kullanicilar.ToListAsync(), k => Assert.Equal(Simdi, k.SonGirisTarihi));
    }

    [Fact]
    public async Task F22_Yanlis_Parolayla_Demo_Hesabina_Giris_Yapilamaz()
    {
        await KullanicilariYukleAsync();

        await using var baglam = _veri.YeniBaglam();
        var servis = new GirisServisi(new KullaniciRepository(baglam), KimlikYardimcisi.HizliOzetleyici, new OturumYoneticisi(), new SabitSaat(Simdi));

        var baskaHesabinParolasi = DemoVeriYukleyici.DemoHesaplari.First(h => h.KullaniciAdi != "eczaci").Parola;

        var sonuc = await servis.GirisYapAsync("eczaci", baskaHesabinParolasi);

        Assert.False(sonuc.Basarili);
    }

    [Fact]
    public async Task F22_Ikinci_Yuklemede_Tekrar_Eklenmez()
    {
        await KullanicilariYukleAsync();

        var ikinci = await KullanicilariYukleAsync();

        await using var baglam = _veri.YeniBaglam();
        Assert.False(ikinci);
        Assert.Equal(3, await baglam.Kullanicilar.CountAsync());
    }

    [Fact]
    public async Task F22_YukleAsync_Urunlerle_Birlikte_Kullanicilari_Da_Ekler_Ve_Ikinci_Cagri_False_Doner()
    {
        await using (var baglam = _veri.YeniBaglam())
        {
            Assert.True(await new DemoVeriYukleyici(KimlikYardimcisi.HizliOzetleyici, DemoVeriBoyutu.Kucuk).YukleAsync(baglam, Simdi));
        }

        await using (var baglam = _veri.YeniBaglam())
        {
            Assert.Equal(3, await baglam.Kullanicilar.CountAsync());
            Assert.True(await baglam.Urunler.AnyAsync());
            Assert.False(await new DemoVeriYukleyici(KimlikYardimcisi.HizliOzetleyici, DemoVeriBoyutu.Kucuk).YukleAsync(baglam, Simdi));
        }
    }

    [Fact]
    public async Task F22_Kullanicilar_Varsa_Urunler_Yine_Yuklenir_Ve_Kullanici_Sayisi_Artmaz()
    {
        await KullanicilariYukleAsync();

        await using var baglam = _veri.YeniBaglam();
        var sonuc = await new DemoVeriYukleyici(KimlikYardimcisi.HizliOzetleyici, DemoVeriBoyutu.Kucuk).YukleAsync(baglam, Simdi);

        Assert.True(sonuc);
        Assert.Equal(3, await baglam.Kullanicilar.CountAsync());
        Assert.True(await baglam.Urunler.AnyAsync());
    }
}
