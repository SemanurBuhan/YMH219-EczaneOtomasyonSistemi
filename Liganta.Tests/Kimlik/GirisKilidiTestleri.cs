using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Kimlik;

public class GirisKilidiTestleri
{
    private static readonly DateTime Baslangic = new(2026, 12, 18, 10, 0, 0);
    private const string Yanlis = "YanlisParola1";

    private readonly SahteKullaniciRepository _kullanicilar = new();
    private readonly SahteDenetimKaydedici _denetim = new();
    private readonly OturumYoneticisi _oturum = new();
    private readonly AyarlanabilirSaat _saat = new(Baslangic);
    private readonly GirisServisi _servis;

    public GirisKilidiTestleri()
    {
        _servis = new GirisServisi(_kullanicilar, KimlikYardimcisi.HizliOzetleyici, _oturum, _saat, _denetim);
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

    private async Task<GirisSonucu> YanlisDene(int kez, string ad = "ayse.yilmaz")
    {
        GirisSonucu? son = null;
        for (var i = 0; i < kez; i++)
        {
            son = await _servis.GirisYapAsync(ad, Yanlis);
        }
        return son!;
    }

    [Fact]
    public async Task E20_Yanlis_Parola_Mesaji_Ne_Yapilacagini_Soyler()
    {
        KullaniciEkle();

        var sonuc = await _servis.GirisYapAsync("ayse.yilmaz", Yanlis);

        Assert.Equal(GirisHataTuru.ParolaYanlis, sonuc.HataTuru);
        Assert.Contains("Büyük ve küçük harfe dikkat ederek tekrar deneyin", sonuc.HataMesaji);
        Assert.Contains("eczacıdan sıfırlamasını isteyin", sonuc.HataMesaji);
    }

    [Fact]
    public async Task E20_Eczaci_Icin_Sifirlama_Mesaji_Baska_Eczaciyi_Soyler()
    {
        KullaniciEkle("eczaci.biri", Rol.Eczaci);

        var sonuc = await _servis.GirisYapAsync("eczaci.biri", Yanlis);

        Assert.Contains("başka bir eczacı hesabıyla sıfırlatın", sonuc.HataMesaji);
    }

    [Fact]
    public async Task E20_Kalan_Hak_Ikiden_Fazlaysa_Mesajda_Hak_Sayisi_Yoktur()
    {
        KullaniciEkle();

        var sonuc = await YanlisDene(2);

        Assert.Equal(3, sonuc.KalanDenemeHakki);
        Assert.DoesNotContain("deneme hakkınız kaldı", sonuc.HataMesaji);
    }

    [Fact]
    public async Task E20_Kalan_Hak_Iken_Mesajda_Belirtilir()
    {
        KullaniciEkle();

        var ucuncu = await YanlisDene(3);
        var dorduncu = await _servis.GirisYapAsync("ayse.yilmaz", Yanlis);

        Assert.Equal(2, ucuncu.KalanDenemeHakki);
        Assert.Contains("2 deneme hakkınız kaldı", ucuncu.HataMesaji);
        Assert.Equal(1, dorduncu.KalanDenemeHakki);
        Assert.Contains("1 deneme hakkınız kaldı", dorduncu.HataMesaji);
        Assert.Contains("5 dakika kilitlenir", dorduncu.HataMesaji);
    }

    [Fact]
    public async Task E20_Dort_Yanlis_Denemede_Hesap_Kilitlenmez()
    {
        var kullanici = KullaniciEkle();

        await YanlisDene(4);

        Assert.False(kullanici.KilitliMi(_saat.GetUtcNow().UtcDateTime));
        Assert.DoesNotContain(_denetim.Kayitlar, k => k.Islem == DenetimIslemi.HesapKilitlendi);
    }

    [Fact]
    public async Task E20_Besinci_Yanlis_Denemede_Hesap_Kilitlenir_Ve_Sonuc_Kilit_Bilgisi_Verir()
    {
        var kullanici = KullaniciEkle();

        var sonuc = await YanlisDene(5);

        Assert.Equal(GirisHataTuru.HesapKilitli, sonuc.HataTuru);
        Assert.True(sonuc.KilitliMi);
        Assert.Equal(0, sonuc.KalanDenemeHakki);
        Assert.Equal(Baslangic.AddMinutes(5), sonuc.KilitBitisZamani);
        Assert.Equal(5, sonuc.KalanKilitDakikasi);
        Assert.Contains("5 dakika", sonuc.HataMesaji);
        Assert.True(kullanici.KilitliMi(Baslangic));
        Assert.False(_oturum.AcikMi);
    }

    [Fact]
    public async Task E20_Kilitlenince_Denetime_GirisBasarisiz_Ve_HesapKilitlendi_Yazilir()
    {
        KullaniciEkle();

        await YanlisDene(5);

        Assert.Equal(5, _denetim.Kayitlar.Count(k => k.Islem == DenetimIslemi.GirisBasarisiz));
        var kilit = Assert.Single(_denetim.Kayitlar, k => k.Islem == DenetimIslemi.HesapKilitlendi);
        Assert.Equal("ayse.yilmaz", kilit.KullaniciAdi);
        Assert.DoesNotContain(Yanlis, kilit.Aciklama ?? string.Empty);
    }

    [Fact]
    public async Task E20_Kilitliyken_Dogru_Parola_Da_Reddedilir_Ve_Mesaj_Kalan_Dakikayi_Soyler()
    {
        KullaniciEkle();
        await YanlisDene(5);
        _saat.Ilerlet(TimeSpan.FromMinutes(2));

        var sonuc = await _servis.GirisYapAsync("ayse.yilmaz", KimlikYardimcisi.DenemeParolasi);

        Assert.False(sonuc.Basarili);
        Assert.Equal(GirisHataTuru.HesapKilitli, sonuc.HataTuru);
        Assert.Equal(3, sonuc.KalanKilitDakikasi);
        Assert.Contains("3 dakika sonra tekrar deneyin", sonuc.HataMesaji);
        Assert.False(_oturum.AcikMi);
    }

    [Fact]
    public async Task E20_Kilitliyken_Deneme_Denetime_Yazilir()
    {
        KullaniciEkle();
        await YanlisDene(5);

        await _servis.GirisYapAsync("ayse.yilmaz", KimlikYardimcisi.DenemeParolasi);

        Assert.Contains(_denetim.Kayitlar, k => k.Islem == DenetimIslemi.GirisBasarisiz && k.Aciklama == "Kilitli hesaba giriş denendi.");
    }

    [Fact]
    public async Task E20_Kilitliyken_Yanlis_Deneme_Kilit_Suresini_Uzatmaz()
    {
        var kullanici = KullaniciEkle();
        await YanlisDene(5);
        var bitis = kullanici.KilitBitisZamani;
        _saat.Ilerlet(TimeSpan.FromMinutes(1));

        await _servis.GirisYapAsync("ayse.yilmaz", Yanlis);

        Assert.Equal(bitis, kullanici.KilitBitisZamani);
    }

    [Fact]
    public async Task E20_Bes_Dakika_Sonra_Dogru_Parolayla_Giris_Yapilir_Ve_Sayac_Sifirlanir()
    {
        var kullanici = KullaniciEkle();
        await YanlisDene(5);
        _saat.Ilerlet(TimeSpan.FromMinutes(5));

        var sonuc = await _servis.GirisYapAsync("ayse.yilmaz", KimlikYardimcisi.DenemeParolasi);

        Assert.True(sonuc.Basarili);
        Assert.True(_oturum.AcikMi);
        Assert.Equal(0, kullanici.HataliGirisSayisi);
        Assert.Null(kullanici.KilitBitisZamani);
    }

    [Fact]
    public async Task E20_Kilit_Bitince_Yanlis_Deneme_Sayaci_Birden_Baslatir()
    {
        var kullanici = KullaniciEkle();
        await YanlisDene(5);
        _saat.Ilerlet(TimeSpan.FromMinutes(6));

        var sonuc = await _servis.GirisYapAsync("ayse.yilmaz", Yanlis);

        Assert.Equal(GirisHataTuru.ParolaYanlis, sonuc.HataTuru);
        Assert.Equal(1, kullanici.HataliGirisSayisi);
        Assert.Equal(4, sonuc.KalanDenemeHakki);
    }

    [Fact]
    public async Task E20_Basarili_Giris_Onceki_Hatali_Sayaci_Sifirlar()
    {
        var kullanici = KullaniciEkle();
        await YanlisDene(3);

        await _servis.GirisYapAsync("ayse.yilmaz", KimlikYardimcisi.DenemeParolasi);

        Assert.Equal(0, kullanici.HataliGirisSayisi);
    }

    [Fact]
    public async Task E20_Olmayan_Kullanici_Sayac_Tutmaz_Ve_Kilitlenmez()
    {
        var kullanici = KullaniciEkle();

        var sonuc = await YanlisDene(8, "yok.kisi");

        Assert.Equal(GirisHataTuru.KullaniciBulunamadi, sonuc.HataTuru);
        Assert.Equal(GirisServisi.HataliGirisMesaji, sonuc.HataMesaji);
        Assert.Null(sonuc.KalanDenemeHakki);
        Assert.Equal(0, kullanici.HataliGirisSayisi);
        Assert.Equal(0, _kullanicilar.KaydetSayisi);
    }

    [Fact]
    public async Task E20_Pasif_Kullanici_Dogru_Parolayla_Hesap_Kapali_Mesaji_Alir_Sayac_Artmaz()
    {
        var kullanici = KullaniciEkle("pasif.kisi", aktif: false);

        var dogru = await _servis.GirisYapAsync("pasif.kisi", KimlikYardimcisi.DenemeParolasi);
        var yanlis = await _servis.GirisYapAsync("pasif.kisi", Yanlis);

        Assert.Equal(GirisHataTuru.HesapPasif, dogru.HataTuru);
        Assert.Equal("Hesabınız kapatılmış. Eczacıyla görüşün.", dogru.HataMesaji);
        Assert.Equal(GirisServisi.HataliGirisMesaji, yanlis.HataMesaji);
        Assert.Equal(0, kullanici.HataliGirisSayisi);
    }

    [Fact]
    public async Task E20_Bos_Alan_Bos_Alan_Turu_Ve_Yol_Gosteren_Mesaj_Verir()
    {
        var sonuc = await _servis.GirisYapAsync("", "");

        Assert.Equal(GirisHataTuru.BosAlan, sonuc.HataTuru);
        Assert.Equal(GirisMesajlari.BosAlan, sonuc.HataMesaji);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task E20_Iki_Kullanicinin_Sayaclari_Birbirinden_Bagimsizdir()
    {
        var ayse = KullaniciEkle("ayse.yilmaz");
        var can = KullaniciEkle("can.demir");

        await YanlisDene(5, "ayse.yilmaz");
        var sonuc = await _servis.GirisYapAsync("can.demir", KimlikYardimcisi.DenemeParolasi);

        Assert.True(ayse.KilitliMi(Baslangic));
        Assert.True(sonuc.Basarili);
        Assert.Equal(0, can.HataliGirisSayisi);
    }
}
