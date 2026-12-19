using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Kimlik;

public class GirisServisiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 17, 10, 0, 0);

    private readonly SahteKullaniciRepository _kullanicilar = new();
    private readonly SahteDenetimKaydedici _denetim = new();
    private readonly OturumYoneticisi _oturum = new();
    private readonly GirisServisi _servis;

    public GirisServisiTestleri()
    {
        _servis = new GirisServisi(_kullanicilar, KimlikYardimcisi.HizliOzetleyici, _oturum, new SabitSaat(Simdi), _denetim);
    }

    private Kullanici KullaniciEkle(string ad = "ayse.yilmaz", Rol rol = Rol.Kalfa, bool aktif = true)
    {
        var kullanici = KimlikYardimcisi.KullaniciOlustur(rol, ad);
        if (!aktif)
        {
            kullanici.Pasiflestir();
        }
        _kullanicilar.Kullanicilar.Add(kullanici);
        return kullanici;
    }

    [Fact]
    public async Task F21_Basarili_Giris_Oturum_Baslatir_Ve_SonGirisTarihi_Yazar()
    {
        var kullanici = KullaniciEkle();

        var sonuc = await _servis.GirisYapAsync("ayse.yilmaz", KimlikYardimcisi.DenemeParolasi);

        Assert.True(sonuc.Basarili);
        Assert.Null(sonuc.HataMesaji);
        Assert.Equal(kullanici.Id, sonuc.Oturum!.KullaniciId);
        Assert.True(_oturum.AcikMi);
        Assert.Equal(Rol.Kalfa, _oturum.Rol);
        Assert.Equal(Simdi, kullanici.SonGirisTarihi);
        Assert.Equal(1, _kullanicilar.KaydetSayisi);
    }

    [Fact]
    public async Task F21_Kullanici_Adi_Buyuk_Harf_Ve_Bosluklu_Yazilsa_Da_Giris_Yapar()
    {
        KullaniciEkle();

        var sonuc = await _servis.GirisYapAsync("  Ayse.Yilmaz ", KimlikYardimcisi.DenemeParolasi);

        Assert.True(sonuc.Basarili);
    }

    [Theory]
    [InlineData("ışıl.caglar")]
    [InlineData("isil.çağlar")]
    [InlineData("IŞIL.ÇAĞLAR")]
    [InlineData("İSİL.CAGLAR")]
    [InlineData("Isil.Caglar")]
    public async Task Giriste_Turkce_Harfler_Sadelestirilir_I_Ile_I_Ayni_Sayilir(string yazilan)
    {
        KullaniciEkle("isil.caglar");

        var sonuc = await _servis.GirisYapAsync(yazilan, KimlikYardimcisi.DenemeParolasi);

        Assert.True(sonuc.Basarili);
    }

    [Fact]
    public async Task F21_Yanlis_Parola_Olmayan_Kullanici_Ve_Pasif_Kullanici_Kendi_Mesajlarini_Alir()
    {
        KullaniciEkle("ayse.yilmaz");
        KullaniciEkle("pasif.kisi", aktif: false);

        var yanlisParola = await _servis.GirisYapAsync("ayse.yilmaz", "YanlisParola1");
        var olmayan = await _servis.GirisYapAsync("yok.kisi", KimlikYardimcisi.DenemeParolasi);
        var pasif = await _servis.GirisYapAsync("pasif.kisi", KimlikYardimcisi.DenemeParolasi);

        Assert.All(new[] { yanlisParola, olmayan, pasif }, s =>
        {
            Assert.False(s.Basarili);
            Assert.Null(s.Oturum);
        });
        Assert.Equal(GirisHataTuru.ParolaYanlis, yanlisParola.HataTuru);
        Assert.Equal(GirisHataTuru.KullaniciBulunamadi, olmayan.HataTuru);
        Assert.Equal(GirisServisi.HataliGirisMesaji, olmayan.HataMesaji);
        Assert.Equal(GirisHataTuru.HesapPasif, pasif.HataTuru);
        Assert.Equal(GirisMesajlari.HesapPasif, pasif.HataMesaji);
        Assert.False(_oturum.AcikMi);
    }

    [Fact]
    public async Task F21_Basarisiz_Giris_SonGirisTarihini_Degistirmez()
    {
        var kullanici = KullaniciEkle();

        await _servis.GirisYapAsync("ayse.yilmaz", "YanlisParola1");

        Assert.Null(kullanici.SonGirisTarihi);
        Assert.Equal(1, _kullanicilar.KaydetSayisi);
    }

    [Theory]
    [InlineData("", "Parola1234")]
    [InlineData("   ", "Parola1234")]
    [InlineData("ayse.yilmaz", "")]
    [InlineData(null, null)]
    public async Task F21_Bos_Alanlar_Bos_Alan_Mesaji_Verir_Ve_Denetim_Yazmaz(string? ad, string? parola)
    {
        KullaniciEkle();

        var sonuc = await _servis.GirisYapAsync(ad!, parola!);

        Assert.False(sonuc.Basarili);
        Assert.Equal(GirisServisi.BosAlanMesaji, sonuc.HataMesaji);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task Pasif_Oturum_Kapatilinca_Oturum_Kapanir_Ve_Denetim_Kaydi_Yazilir()
    {
        var kullanici = KullaniciEkle();
        await _servis.GirisYapAsync("ayse.yilmaz", KimlikYardimcisi.DenemeParolasi);
        _denetim.Kayitlar.Clear();

        await _servis.PasifOturumuKapatAsync();

        Assert.False(_oturum.AcikMi);
        var kayit = Assert.Single(_denetim.Kayitlar);
        Assert.Equal(DenetimIslemi.PasifHesapIslemDenedi, kayit.Islem);
        Assert.Equal(kullanici.Id, kayit.KullaniciId);
        Assert.Equal("ayse.yilmaz", kayit.KullaniciAdi);
        Assert.False(DenetimKaydi.IslemSayilirMi(DenetimIslemi.PasifHesapIslemDenedi));
        Assert.Equal("Pasif hesapla işlem denendi, oturum kapatıldı", DenetimKaydi.IslemAdiGetir(DenetimIslemi.PasifHesapIslemDenedi));
    }

    [Fact]
    public async Task Oturum_Kapaliyken_Pasif_Oturum_Kapatma_Denetim_Yazmaz()
    {
        await _servis.PasifOturumuKapatAsync();

        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task Gecersiz_Bildirimi_Yalnizca_Acik_Oturumda_Olay_Firlatir()
    {
        var sayac = 0;
        _oturum.GecersizKaldi += (_, _) => sayac++;

        _oturum.GecersizBildir();
        KullaniciEkle();
        await _servis.GirisYapAsync("ayse.yilmaz", KimlikYardimcisi.DenemeParolasi);
        _oturum.GecersizBildir();

        Assert.Equal(1, sayac);
        Assert.Equal("Hesabınız pasifleştirildi. Eczacınızla görüşün.", new OturumGecersizHatasi().Message);
    }

    [Fact]
    public async Task F21_Basarili_Giris_Denetim_Kaydi_Yazar()
    {
        var kullanici = KullaniciEkle();

        await _servis.GirisYapAsync("ayse.yilmaz", KimlikYardimcisi.DenemeParolasi);

        var kayit = Assert.Single(_denetim.Kayitlar);
        Assert.Equal(DenetimIslemi.GirisBasarili, kayit.Islem);
        Assert.Equal(kullanici.Id, kayit.KullaniciId);
        Assert.Equal("ayse.yilmaz", kayit.KullaniciAdi);
    }

    [Fact]
    public async Task F21_Basarisiz_Giris_Denetim_Kaydi_Yazar_Ve_Parolayi_Icermez()
    {
        KullaniciEkle();

        await _servis.GirisYapAsync("ayse.yilmaz", "YanlisParola1");
        await _servis.GirisYapAsync("yok.kisi", "BaskaParola2");

        Assert.Equal(2, _denetim.Kayitlar.Count);
        Assert.All(_denetim.Kayitlar, k => Assert.Equal(DenetimIslemi.GirisBasarisiz, k.Islem));
        Assert.All(_denetim.Kayitlar, k =>
        {
            Assert.DoesNotContain("YanlisParola1", k.Aciklama ?? string.Empty);
            Assert.DoesNotContain("BaskaParola2", k.Aciklama ?? string.Empty);
        });
        Assert.Equal("yok.kisi", _denetim.Kayitlar[1].KullaniciAdi);
        Assert.Null(_denetim.Kayitlar[1].KullaniciId);
    }

    [Fact]
    public async Task F21_Cikis_Oturumu_Kapatir_Ve_Cikis_Kaydi_Yazar()
    {
        var kullanici = KullaniciEkle();
        await _servis.GirisYapAsync("ayse.yilmaz", KimlikYardimcisi.DenemeParolasi);

        await _servis.CikisYapAsync();

        Assert.False(_oturum.AcikMi);
        var son = _denetim.Kayitlar[^1];
        Assert.Equal(DenetimIslemi.Cikis, son.Islem);
        Assert.Equal(kullanici.Id, son.KullaniciId);
    }

    [Fact]
    public async Task F21_Oturum_Yokken_Cikis_Kayit_Yazmaz()
    {
        await _servis.CikisYapAsync();

        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task F21_Ikinci_Kullanici_Girince_Oturum_Yeni_Kullaniciya_Gecer()
    {
        KullaniciEkle("ayse.yilmaz", Rol.Kalfa);
        KullaniciEkle("mehmet.kaya", Rol.Eczaci);
        await _servis.GirisYapAsync("ayse.yilmaz", KimlikYardimcisi.DenemeParolasi);

        await _servis.GirisYapAsync("mehmet.kaya", KimlikYardimcisi.DenemeParolasi);

        Assert.Equal("mehmet.kaya", _oturum.KullaniciAdi);
        Assert.Equal(Rol.Eczaci, _oturum.Rol);
    }

    [Fact]
    public async Task F21_Oturum_Degisti_Olayi_Giris_Ve_Cikista_Tetiklenir()
    {
        KullaniciEkle();
        var olaylar = new List<OturumDegistiOlayBilgisi>();
        _oturum.OturumDegisti += (_, bilgi) => olaylar.Add(bilgi);

        await _servis.GirisYapAsync("ayse.yilmaz", KimlikYardimcisi.DenemeParolasi);
        await _servis.CikisYapAsync();

        Assert.Equal(2, olaylar.Count);
        Assert.True(olaylar[0].GirisYapildi);
        Assert.False(olaylar[1].GirisYapildi);
    }
}
