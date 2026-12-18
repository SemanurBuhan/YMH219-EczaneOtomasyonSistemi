using Liganta.Core.Denetim;
using Liganta.Core.Eczane;
using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Kimlik;

public class IlkKurulumServisiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 18, 9, 0, 0);

    private readonly SahteKullaniciRepository _kullanicilar = new();
    private readonly SahteEczaneBilgisiRepository _eczane = new();
    private readonly SahteDenetimKaydedici _denetim = new();
    private readonly OturumYoneticisi _oturum = new();
    private readonly IlkKurulumServisi _servis;

    public IlkKurulumServisiTestleri()
    {
        _servis = new IlkKurulumServisi(_kullanicilar, _eczane, KimlikYardimcisi.HizliOzetleyici, _oturum, new SabitSaat(Simdi), _denetim);
    }

    private static IlkKurulumBilgisi GecerliBilgi(
        string eczaneAdi = "Çam Eczanesi",
        string il = "Ankara",
        string ilce = "Çankaya",
        string adSoyad = "Zeynep Kaya",
        string kullaniciAdi = "zeynep.kaya",
        string parola = "Parola1234",
        string parolaTekrar = "Parola1234")
        => new(eczaneAdi, il, ilce, adSoyad, kullaniciAdi, parola, parolaTekrar);

    [Fact]
    public async Task F31_Kullanici_Yokken_Kurulum_Gerekli_Sayilir()
    {
        Assert.True(await _servis.KurulumGerekliMiAsync());
    }

    [Fact]
    public async Task F31_Kullanici_Varken_Kurulum_Gerekli_Degildir()
    {
        _kullanicilar.Kullanicilar.Add(KimlikYardimcisi.KullaniciOlustur(Rol.Eczaci));

        Assert.False(await _servis.KurulumGerekliMiAsync());
    }

    [Fact]
    public async Task F31_Kullanici_Varken_Ilk_Kurulum_Reddedilir_Ve_Hicbir_Sey_Eklenmez()
    {
        _kullanicilar.Kullanicilar.Add(KimlikYardimcisi.KullaniciOlustur(Rol.Eczaci));

        var sonuc = await _servis.KurAsync(GecerliBilgi());

        Assert.False(sonuc.Basarili);
        Assert.Equal(IlkKurulumServisi.KurulumYapilmisMesaji, sonuc.Mesaj);
        Assert.Null(sonuc.Oturum);
        Assert.Single(_kullanicilar.Kullanicilar);
        Assert.Null(_eczane.Bilgi);
        Assert.False(_oturum.AcikMi);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task F31_Pasif_Kullanici_Bile_Varsa_Kurulum_Reddedilir()
    {
        var pasif = KimlikYardimcisi.KullaniciOlustur(Rol.Eczaci);
        pasif.Pasiflestir();
        _kullanicilar.Kullanicilar.Add(pasif);

        var sonuc = await _servis.KurAsync(GecerliBilgi());

        Assert.False(sonuc.Basarili);
    }

    [Fact]
    public async Task F31_Gecerli_Bilgiyle_Eczane_Ve_Eczaci_Olusur_Ve_Oturum_Acilir()
    {
        var sonuc = await _servis.KurAsync(GecerliBilgi());

        Assert.True(sonuc.Basarili);
        var eczaci = Assert.Single(_kullanicilar.Kullanicilar);
        Assert.Equal(Rol.Eczaci, eczaci.Rol);
        Assert.Equal("zeynep.kaya", eczaci.KullaniciAdi);
        Assert.Equal(Simdi, eczaci.SonGirisTarihi);
        Assert.Equal("Çam Eczanesi", _eczane.Bilgi!.Ad);
        Assert.Equal("Ankara, Çankaya", _eczane.Bilgi.KonumMetni);
        Assert.True(_oturum.AcikMi);
        Assert.Equal(Rol.Eczaci, _oturum.Rol);
        Assert.Equal(eczaci.Id, sonuc.Oturum!.KullaniciId);
        Assert.Equal(1, _kullanicilar.KaydetSayisi);
        Assert.Equal(1, _eczane.KaydetSayisi);
    }

    [Fact]
    public async Task F31_Parola_Duz_Saklanmaz_Ozetle_Saklanir()
    {
        await _servis.KurAsync(GecerliBilgi());

        var eczaci = Assert.Single(_kullanicilar.Kullanicilar);
        Assert.DoesNotContain("Parola1234", eczaci.ParolaOzeti);
        Assert.True(KimlikYardimcisi.HizliOzetleyici.Dogrula("Parola1234", eczaci.ParolaOzeti));
    }

    [Fact]
    public async Task F31_Kurulum_Denetim_Kaydina_Parolasiz_Yazilir()
    {
        await _servis.KurAsync(GecerliBilgi());

        var kayit = Assert.Single(_denetim.Kayitlar);
        Assert.Equal(DenetimIslemi.IlkKurulumYapildi, kayit.Islem);
        Assert.Equal("zeynep.kaya", kayit.KullaniciAdi);
        Assert.Contains("Çam Eczanesi", kayit.Aciklama);
        Assert.DoesNotContain("Parola1234", kayit.Aciklama);
    }

    [Fact]
    public async Task F31_Eczane_Satiri_Onceden_Varsa_Guncellenir_Yeni_Satir_Acilmaz()
    {
        var onceki = new EczaneBilgisi("Eski Ad", "İzmir", "Konak", Simdi.AddDays(-1));
        _eczane.Bilgi = onceki;

        await _servis.KurAsync(GecerliBilgi());

        Assert.Same(onceki, _eczane.Bilgi);
        Assert.Equal("Çam Eczanesi", onceki.Ad);
    }

    [Fact]
    public async Task F31_Bos_Eczane_Adi_Gecersiz_Sayilir_Ve_Kaydedilmez()
    {
        var sonuc = await _servis.KurAsync(GecerliBilgi(eczaneAdi: " "));

        Assert.False(sonuc.Basarili);
        Assert.False(sonuc.Hatalar.AlanGecerliMi(EczaneBilgisi.AdAlani));
        Assert.Empty(_kullanicilar.Kullanicilar);
        Assert.Null(_eczane.Bilgi);
        Assert.False(_oturum.AcikMi);
    }

    [Fact]
    public async Task F31_Bos_Il_Ve_Ilce_Gecersiz_Sayilir()
    {
        var sonuc = await _servis.KurAsync(GecerliBilgi(il: "", ilce: ""));

        Assert.False(sonuc.Hatalar.AlanGecerliMi(EczaneBilgisi.IlAlani));
        Assert.False(sonuc.Hatalar.AlanGecerliMi(EczaneBilgisi.IlceAlani));
    }

    [Fact]
    public async Task F31_Gecersiz_Kullanici_Adi_Ve_Zayif_Parola_Alan_Hatasi_Verir()
    {
        var sonuc = await _servis.KurAsync(GecerliBilgi(kullaniciAdi: "Ayşe!", parola: "kisa", parolaTekrar: "kisa"));

        Assert.False(sonuc.Basarili);
        Assert.False(sonuc.Hatalar.AlanGecerliMi(KullaniciAlanlari.KullaniciAdi));
        Assert.False(sonuc.Hatalar.AlanGecerliMi(KullaniciAlanlari.Parola));
        Assert.Empty(_kullanicilar.Kullanicilar);
    }

    [Fact]
    public async Task F31_Parola_Tekrari_Uyusmazsa_Kurulum_Yapilmaz()
    {
        var sonuc = await _servis.KurAsync(GecerliBilgi(parolaTekrar: "Baska1234"));

        Assert.False(sonuc.Basarili);
        Assert.False(sonuc.Hatalar.AlanGecerliMi(KullaniciAlanlari.ParolaTekrar));
    }

    [Fact]
    public async Task F31_Bos_Ad_Soyad_Reddedilir()
    {
        var sonuc = await _servis.KurAsync(GecerliBilgi(adSoyad: ""));

        Assert.False(sonuc.Hatalar.AlanGecerliMi(KullaniciAlanlari.AdSoyad));
    }

    [Fact]
    public async Task F31_Kurulum_Bilgisi_Bos_Olamaz()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _servis.KurAsync(null!));
    }
}
