using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Kimlik;

public class HesapServisiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 18, 12, 0, 0);

    private readonly SahteKullaniciRepository _kullanicilar = new();
    private readonly SahteDenetimKaydedici _denetim = new();
    private readonly OturumYoneticisi _oturum = new();
    private readonly GirisServisi _giris;
    private readonly HesapServisi _servis;
    private readonly Kullanici _kullanici;

    public HesapServisiTestleri()
    {
        _giris = new GirisServisi(_kullanicilar, KimlikYardimcisi.HizliOzetleyici, _oturum, new SabitSaat(Simdi), _denetim);
        _servis = new HesapServisi(_kullanicilar, KimlikYardimcisi.HizliOzetleyici, _oturum, _giris, _denetim);
        _kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "ayse.yilmaz");
        _kullanicilar.Kullanicilar.Add(_kullanici);
        _oturum.Baslat(_kullanici, Simdi);
    }

    [Fact]
    public async Task F33_Dogru_Eski_Parolayla_Yeni_Parola_Kaydedilir_Ve_Denetime_Dusar()
    {
        var sonuc = await _servis.ParolaDegistirAsync(KimlikYardimcisi.DenemeParolasi, "Yeni12345", "Yeni12345");

        Assert.True(sonuc.Basarili);
        Assert.True(KimlikYardimcisi.HizliOzetleyici.Dogrula("Yeni12345", _kullanici.ParolaOzeti));
        Assert.Equal(1, _kullanicilar.KaydetSayisi);
        var kayit = Assert.Single(_denetim.Kayitlar);
        Assert.Equal(DenetimIslemi.ParolaDegistirildi, kayit.Islem);
        Assert.DoesNotContain("Yeni12345", kayit.Aciklama);
    }

    [Fact]
    public async Task F33_Eski_Parola_Yanlissa_Reddedilir_Ve_Parola_Degismez()
    {
        var eskiOzet = _kullanici.ParolaOzeti;

        var sonuc = await _servis.ParolaDegistirAsync("Yanlis1234", "Yeni12345", "Yeni12345");

        Assert.False(sonuc.Basarili);
        Assert.Equal(HesapServisi.EskiParolaYanlisMesaji, sonuc.Hatalar.IlkHata(KullaniciAlanlari.EskiParola));
        Assert.Equal(eskiOzet, _kullanici.ParolaOzeti);
        Assert.Empty(_denetim.Kayitlar);
        Assert.Equal(0, _kullanicilar.KaydetSayisi);
    }

    [Fact]
    public async Task F33_Bos_Eski_Parola_Alan_Hatasi_Verir()
    {
        var sonuc = await _servis.ParolaDegistirAsync("", "Yeni12345", "Yeni12345");

        Assert.False(sonuc.Hatalar.AlanGecerliMi(KullaniciAlanlari.EskiParola));
    }

    [Fact]
    public async Task F33_Yeni_Parola_ParolaKuralina_Uymazsa_Reddedilir()
    {
        var sonuc = await _servis.ParolaDegistirAsync(KimlikYardimcisi.DenemeParolasi, "kisa1", "kisa1");

        Assert.False(sonuc.Basarili);
        Assert.False(sonuc.Hatalar.AlanGecerliMi(KullaniciAlanlari.Parola));
        Assert.True(KimlikYardimcisi.HizliOzetleyici.Dogrula(KimlikYardimcisi.DenemeParolasi, _kullanici.ParolaOzeti));
    }

    [Fact]
    public async Task F33_Yeni_Parola_Tekrari_Uyusmazsa_Reddedilir()
    {
        var sonuc = await _servis.ParolaDegistirAsync(KimlikYardimcisi.DenemeParolasi, "Yeni12345", "Yeni54321");

        Assert.False(sonuc.Hatalar.AlanGecerliMi(KullaniciAlanlari.ParolaTekrar));
    }

    [Fact]
    public async Task F33_Yeni_Parola_Eskisiyle_Ayniysa_Reddedilir()
    {
        var sonuc = await _servis.ParolaDegistirAsync(KimlikYardimcisi.DenemeParolasi, KimlikYardimcisi.DenemeParolasi, KimlikYardimcisi.DenemeParolasi);

        Assert.False(sonuc.Basarili);
        Assert.False(sonuc.Hatalar.AlanGecerliMi(KullaniciAlanlari.Parola));
    }

    [Fact]
    public async Task F33_Oturum_Yokken_Parola_Degistirilemez()
    {
        _oturum.Kapat();

        var sonuc = await _servis.ParolaDegistirAsync(KimlikYardimcisi.DenemeParolasi, "Yeni12345", "Yeni12345");

        Assert.False(sonuc.Basarili);
        Assert.Equal(HesapServisi.OturumYokMesaji, sonuc.Mesaj);
    }

    [Fact]
    public async Task F33_Hesap_Pasiflestirilmisse_Parola_Degistirilemez()
    {
        _kullanici.Pasiflestir();

        var sonuc = await _servis.ParolaDegistirAsync(KimlikYardimcisi.DenemeParolasi, "Yeni12345", "Yeni12345");

        Assert.False(sonuc.Basarili);
        Assert.Contains("kapatılmış", sonuc.Mesaj);
    }

    [Fact]
    public async Task F33_Parola_Degisince_Eski_Parola_Girisi_Gecmez_Yeni_Parola_Gecer()
    {
        await _servis.ParolaDegistirAsync(KimlikYardimcisi.DenemeParolasi, "Yeni12345", "Yeni12345");
        await _servis.OturumuKapatAsync();

        var eski = await _giris.GirisYapAsync("ayse.yilmaz", KimlikYardimcisi.DenemeParolasi);
        var yeni = await _giris.GirisYapAsync("ayse.yilmaz", "Yeni12345");

        Assert.False(eski.Basarili);
        Assert.True(yeni.Basarili);
    }

    [Fact]
    public async Task F33_Oturum_Kapatma_Oturumu_Bitirir_Ve_Cikis_Kaydi_Yazar()
    {
        await _servis.OturumuKapatAsync();

        Assert.False(_oturum.AcikMi);
        Assert.Equal(DenetimIslemi.Cikis, Assert.Single(_denetim.Kayitlar).Islem);
    }

    [Fact]
    public async Task F33_Oturum_Yokken_Kapatmak_Hata_Vermez_Ve_Kayit_Yazmaz()
    {
        _oturum.Kapat();

        await _servis.OturumuKapatAsync();

        Assert.Empty(_denetim.Kayitlar);
    }
}
