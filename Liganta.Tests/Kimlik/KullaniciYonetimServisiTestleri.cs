using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Kimlik;

public class KullaniciYonetimServisiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 18, 11, 0, 0);

    private readonly SahteKullaniciRepository _kullanicilar = new();
    private readonly SahteKullaniciYonetimRepository _yonetim;
    private readonly SahteDenetimKaydedici _denetim = new();
    private readonly OturumYoneticisi _oturum = new();
    private readonly KullaniciYonetimServisi _servis;
    private readonly Kullanici _oturumEczacisi;

    public KullaniciYonetimServisiTestleri()
    {
        _yonetim = new SahteKullaniciYonetimRepository(_kullanicilar);
        _servis = new KullaniciYonetimServisi(
            _kullanicilar,
            _yonetim,
            KimlikYardimcisi.HizliOzetleyici,
            new OturumYetkiDenetleyicisi(_oturum),
            _oturum,
            new SabitSaat(Simdi),
            _denetim);
        _oturumEczacisi = KimlikYardimcisi.KullaniciOlustur(Rol.Eczaci, "eczaci.oturum");
        _kullanicilar.Kullanicilar.Add(_oturumEczacisi);
        _oturum.Baslat(_oturumEczacisi, Simdi);
    }

    private Kullanici KullaniciEkle(string ad, Rol rol = Rol.Kalfa, bool aktif = true)
    {
        var kullanici = KimlikYardimcisi.KullaniciOlustur(rol, ad);
        if (!aktif)
        {
            kullanici.Pasiflestir();
        }
        _kullanicilar.Kullanicilar.Add(kullanici);
        return kullanici;
    }

    private static YeniKullaniciBilgisi YeniBilgi(
        string kullaniciAdi = "mehmet.demir",
        Rol rol = Rol.Kalfa,
        string parola = "Parola1234",
        string parolaTekrar = "Parola1234",
        string adSoyad = "Mehmet Demir")
        => new(adSoyad, kullaniciAdi, rol, parola, parolaTekrar);

    private void BaskaRolleOturumAc(Rol rol)
    {
        var kullanici = KimlikYardimcisi.KullaniciOlustur(rol, "baska.oturum");
        _oturum.Baslat(kullanici, Simdi);
    }

    [Fact]
    public async Task F32_Eczaci_Yeni_Kullanici_Ekler_Ve_Parola_Ozetle_Saklanir()
    {
        var sonuc = await _servis.EkleAsync(YeniBilgi());

        Assert.True(sonuc.Basarili);
        var eklenen = _kullanicilar.Kullanicilar.Single(k => k.KullaniciAdi == "mehmet.demir");
        Assert.Equal(Rol.Kalfa, eklenen.Rol);
        Assert.Equal(Simdi, eklenen.OlusturmaTarihi);
        Assert.DoesNotContain("Parola1234", eklenen.ParolaOzeti);
        Assert.Equal(eklenen.Id, sonuc.KullaniciId);
        Assert.True(KimlikYardimcisi.HizliOzetleyici.Dogrula("Parola1234", eklenen.ParolaOzeti));
    }

    [Fact]
    public async Task F32_Kullanici_Ekleme_Denetim_Kaydina_Parolasiz_Dusar()
    {
        await _servis.EkleAsync(YeniBilgi());

        var kayit = Assert.Single(_denetim.Kayitlar);
        Assert.Equal(DenetimIslemi.KullaniciEklendi, kayit.Islem);
        Assert.Contains("mehmet.demir", kayit.Aciklama);
        Assert.DoesNotContain("Parola1234", kayit.Aciklama);
    }

    [Fact]
    public async Task F32_Ayni_Kullanici_Adi_Reddedilir()
    {
        KullaniciEkle("mehmet.demir");

        var sonuc = await _servis.EkleAsync(YeniBilgi());

        Assert.False(sonuc.Basarili);
        Assert.False(sonuc.Hatalar.AlanGecerliMi(KullaniciAlanlari.KullaniciAdi));
        Assert.Equal(2, _kullanicilar.Kullanicilar.Count);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task F32_Kullanici_Adi_Buyuk_Harfle_Yazilsa_Da_Cakisma_Yakalanir()
    {
        KullaniciEkle("mehmet.demir");

        var sonuc = await _servis.EkleAsync(YeniBilgi(kullaniciAdi: "  Mehmet.Demir "));

        Assert.False(sonuc.Basarili);
    }

    [Fact]
    public async Task F32_Pasif_Kullanicinin_Adi_Cakisirsa_Mesaj_Aktiflestirmeyi_Onerir()
    {
        KullaniciEkle("mehmet.demir", aktif: false);

        var sonuc = await _servis.EkleAsync(YeniBilgi());

        Assert.Contains("Aktifleştir", sonuc.Hatalar.IlkHata(KullaniciAlanlari.KullaniciAdi));
    }

    [Fact]
    public async Task F32_Zayif_Parola_Ve_Uyusmayan_Tekrar_Reddedilir()
    {
        var zayif = await _servis.EkleAsync(YeniBilgi(parola: "123", parolaTekrar: "123"));
        var uyusmayan = await _servis.EkleAsync(YeniBilgi(parolaTekrar: "Baska1234"));

        Assert.False(zayif.Hatalar.AlanGecerliMi(KullaniciAlanlari.Parola));
        Assert.False(uyusmayan.Hatalar.AlanGecerliMi(KullaniciAlanlari.ParolaTekrar));
        Assert.Single(_kullanicilar.Kullanicilar);
    }

    [Fact]
    public async Task F32_Tanimsiz_Rol_Reddedilir()
    {
        var sonuc = await _servis.EkleAsync(YeniBilgi(rol: (Rol)99));

        Assert.False(sonuc.Basarili);
        Assert.False(sonuc.Hatalar.AlanGecerliMi(KullaniciAlanlari.Rol));
    }

    [Fact]
    public async Task F32_Gecersiz_Kullanici_Adi_Reddedilir()
    {
        var sonuc = await _servis.EkleAsync(YeniBilgi(kullaniciAdi: "Mehmet Demir"));

        Assert.False(sonuc.Hatalar.AlanGecerliMi(KullaniciAlanlari.KullaniciAdi));
    }

    [Fact]
    public async Task F32_Islem_Yapmamis_Kullanici_Tamamen_Silinir_Ve_Mesaj_Bunu_Soyler()
    {
        var kullanici = KullaniciEkle("hic.islem");

        var sonuc = await _servis.SilAsync(kullanici.Id);

        Assert.Equal(KullaniciSilmeTuru.Silindi, sonuc.Tur);
        Assert.True(sonuc.Basarili);
        Assert.Contains("tamamen silindi", sonuc.Mesaj);
        Assert.DoesNotContain(kullanici, _kullanicilar.Kullanicilar);
        Assert.Equal(1, _yonetim.SilmeSayisi);
        Assert.Equal(DenetimIslemi.KullaniciSilindi, Assert.Single(_denetim.Kayitlar).Islem);
    }

    [Fact]
    public async Task F32_Islem_Yapmis_Kullanici_Pasiflestirilir_Ve_Mesaj_Bunu_Soyler()
    {
        var kullanici = KullaniciEkle("islem.yapti");
        _yonetim.IslemYapanlar.Add(kullanici.Id);

        var sonuc = await _servis.SilAsync(kullanici.Id);

        Assert.Equal(KullaniciSilmeTuru.Pasiflestirildi, sonuc.Tur);
        Assert.True(sonuc.Basarili);
        Assert.Contains("pasifleştirildi", sonuc.Mesaj);
        Assert.Contains("silinmedi", sonuc.Mesaj);
        Assert.False(kullanici.Aktif);
        Assert.Contains(kullanici, _kullanicilar.Kullanicilar);
        Assert.Equal(0, _yonetim.SilmeSayisi);
        Assert.Equal(DenetimIslemi.KullaniciPasiflestirildi, Assert.Single(_denetim.Kayitlar).Islem);
    }

    [Fact]
    public async Task F32_Pasiflestirilen_Kullanici_Yetkisini_Kaybeder()
    {
        var kullanici = KullaniciEkle("islem.yapti");
        _yonetim.IslemYapanlar.Add(kullanici.Id);

        await _servis.SilAsync(kullanici.Id);

        Assert.False(kullanici.YetkisiVarMi(Yetki.Satis));
    }

    [Fact]
    public async Task F32_Zaten_Pasif_Ve_Islem_Yapmis_Kullanici_Tekrar_Pasiflestirilmez()
    {
        var kullanici = KullaniciEkle("pasif.kisi", aktif: false);
        _yonetim.IslemYapanlar.Add(kullanici.Id);

        var sonuc = await _servis.SilAsync(kullanici.Id);

        Assert.Equal(KullaniciSilmeTuru.Reddedildi, sonuc.Tur);
        Assert.Contains("zaten pasif", sonuc.Mesaj);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task F32_Eczaci_Kendini_Silemez_Ya_Da_Pasiflestiremez()
    {
        var sonuc = await _servis.SilAsync(_oturumEczacisi.Id);

        Assert.Equal(KullaniciSilmeTuru.Reddedildi, sonuc.Tur);
        Assert.False(sonuc.Basarili);
        Assert.Contains("Kendi hesabınızı", sonuc.Mesaj);
        Assert.True(_oturumEczacisi.Aktif);
        Assert.Equal(0, _yonetim.SilmeSayisi);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task F32_Son_Aktif_Eczaci_Pasiflestirilemez()
    {
        BaskaRolleOturumAc(Rol.Eczaci);
        var sonEczaci = _oturumEczacisi;
        _yonetim.IslemYapanlar.Add(sonEczaci.Id);

        var sonuc = await _servis.SilAsync(sonEczaci.Id);

        Assert.Equal(KullaniciSilmeTuru.Reddedildi, sonuc.Tur);
        Assert.Contains("son aktif eczacı", sonuc.Mesaj);
        Assert.True(sonEczaci.Aktif);
    }

    [Fact]
    public async Task F32_Son_Aktif_Eczaci_Islem_Yapmamis_Olsa_Da_Silinemez()
    {
        BaskaRolleOturumAc(Rol.Eczaci);

        var sonuc = await _servis.SilAsync(_oturumEczacisi.Id);

        Assert.Equal(KullaniciSilmeTuru.Reddedildi, sonuc.Tur);
        Assert.Contains(_oturumEczacisi, _kullanicilar.Kullanicilar);
    }

    [Fact]
    public async Task F32_Baska_Aktif_Eczaci_Varsa_Eczaci_Pasiflestirilebilir()
    {
        var ikinci = KullaniciEkle("ikinci.eczaci", Rol.Eczaci);
        _yonetim.IslemYapanlar.Add(ikinci.Id);

        var sonuc = await _servis.SilAsync(ikinci.Id);

        Assert.Equal(KullaniciSilmeTuru.Pasiflestirildi, sonuc.Tur);
    }

    [Fact]
    public async Task F32_Pasif_Eczaci_Aktif_Sayilmaz_Bu_Yuzden_Tek_Aktif_Eczaci_Korunur()
    {
        KullaniciEkle("eski.eczaci", Rol.Eczaci, aktif: false);
        var hedef = KullaniciEkle("hedef.eczaci", Rol.Eczaci);
        BaskaRolleOturumAc(Rol.Eczaci);
        _kullanicilar.Kullanicilar.Remove(_oturumEczacisi);

        var sonuc = await _servis.SilAsync(hedef.Id);

        Assert.Equal(KullaniciSilmeTuru.Reddedildi, sonuc.Tur);
    }

    [Fact]
    public async Task F32_Olmayan_Kullanici_Silinmek_Istenirse_Bulunamadi_Mesaji_Doner()
    {
        var sonuc = await _servis.SilAsync(Guid.NewGuid());

        Assert.Equal(KullaniciSilmeTuru.Reddedildi, sonuc.Tur);
        Assert.Equal(KullaniciYonetimServisi.BulunamadiMesaji, sonuc.Mesaj);
    }

    [Fact]
    public async Task F32_Pasif_Kullanici_Yeniden_Aktiflestirilir_Ve_Kilidi_Acilir()
    {
        var kullanici = KullaniciEkle("pasif.kisi", aktif: false);
        for (var i = 0; i < Kullanici.EnFazlaHataliGiris; i++)
        {
            kullanici.HataliGirisKaydet(Simdi);
        }

        var sonuc = await _servis.AktiflestirAsync(kullanici.Id);

        Assert.True(sonuc.Basarili);
        Assert.True(kullanici.Aktif);
        Assert.False(kullanici.KilitliMi(Simdi));
        Assert.Equal(0, kullanici.HataliGirisSayisi);
        Assert.Equal(DenetimIslemi.KullaniciAktiflestirildi, Assert.Single(_denetim.Kayitlar).Islem);
    }

    [Fact]
    public async Task F32_Zaten_Aktif_Kullaniciyi_Aktiflestirmek_Denetim_Kaydi_Yazmaz()
    {
        var kullanici = KullaniciEkle("aktif.kisi");

        var sonuc = await _servis.AktiflestirAsync(kullanici.Id);

        Assert.True(sonuc.Basarili);
        Assert.Contains("zaten aktif", sonuc.Mesaj);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task F32_Olmayan_Kullaniciyi_Aktiflestirmek_Reddedilir()
    {
        var sonuc = await _servis.AktiflestirAsync(Guid.NewGuid());

        Assert.False(sonuc.Basarili);
        Assert.Equal(KullaniciYonetimServisi.BulunamadiMesaji, sonuc.Mesaj);
    }

    [Fact]
    public async Task F32_Parola_Sifirlama_Yeni_Parolayi_Yazar_Kilidi_Acar_Ve_Denetime_Dusar()
    {
        var kullanici = KullaniciEkle("unutkan.kisi");
        for (var i = 0; i < Kullanici.EnFazlaHataliGiris; i++)
        {
            kullanici.HataliGirisKaydet(Simdi);
        }
        Assert.True(kullanici.KilitliMi(Simdi));

        var sonuc = await _servis.ParolaSifirlaAsync(kullanici.Id, "Yeni12345", "Yeni12345");

        Assert.True(sonuc.Basarili);
        Assert.True(KimlikYardimcisi.HizliOzetleyici.Dogrula("Yeni12345", kullanici.ParolaOzeti));
        Assert.False(KimlikYardimcisi.HizliOzetleyici.Dogrula(KimlikYardimcisi.DenemeParolasi, kullanici.ParolaOzeti));
        Assert.False(kullanici.KilitliMi(Simdi));
        var kayit = Assert.Single(_denetim.Kayitlar);
        Assert.Equal(DenetimIslemi.ParolaSifirlandi, kayit.Islem);
        Assert.DoesNotContain("Yeni12345", kayit.Aciklama);
    }

    [Fact]
    public async Task F32_Parola_Sifirlamada_ParolaKurali_Uygulanir()
    {
        var kullanici = KullaniciEkle("unutkan.kisi");
        var eskiOzet = kullanici.ParolaOzeti;

        var sonuc = await _servis.ParolaSifirlaAsync(kullanici.Id, "sadeceharf", "sadeceharf");

        Assert.False(sonuc.Basarili);
        Assert.False(sonuc.Hatalar.AlanGecerliMi(KullaniciAlanlari.Parola));
        Assert.Equal(eskiOzet, kullanici.ParolaOzeti);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task F32_Parola_Sifirlamada_Tekrar_Uyusmazsa_Reddedilir()
    {
        var kullanici = KullaniciEkle("unutkan.kisi");

        var sonuc = await _servis.ParolaSifirlaAsync(kullanici.Id, "Yeni12345", "Yeni54321");

        Assert.False(sonuc.Hatalar.AlanGecerliMi(KullaniciAlanlari.ParolaTekrar));
    }

    [Fact]
    public async Task F32_Eczaci_Kendi_Parolasini_Sifirlayamaz()
    {
        var sonuc = await _servis.ParolaSifirlaAsync(_oturumEczacisi.Id, "Yeni12345", "Yeni12345");

        Assert.False(sonuc.Basarili);
        Assert.Contains("Parola değiştir", sonuc.Mesaj);
        Assert.True(KimlikYardimcisi.HizliOzetleyici.Dogrula(KimlikYardimcisi.DenemeParolasi, _oturumEczacisi.ParolaOzeti));
    }

    [Fact]
    public async Task F32_Olmayan_Kullanicinin_Parolasi_Sifirlanamaz()
    {
        var sonuc = await _servis.ParolaSifirlaAsync(Guid.NewGuid(), "Yeni12345", "Yeni12345");

        Assert.False(sonuc.Basarili);
    }

    [Fact]
    public async Task F32_Liste_Pasifleri_Gizleyebilir_Ve_Kendi_Satirini_Isaretler()
    {
        KullaniciEkle("aktif.kalfa");
        KullaniciEkle("pasif.kalfa", aktif: false);

        var hepsi = await _servis.ListeleAsync(true);
        var aktifler = await _servis.ListeleAsync(false);

        Assert.Equal(3, hepsi.Count);
        Assert.Equal(2, aktifler.Count);
        Assert.All(aktifler, s => Assert.True(s.Aktif));
        Assert.Single(hepsi, s => s.KendisiMi);
        Assert.True(hepsi.Single(s => s.KendisiMi).Id == _oturumEczacisi.Id);
        Assert.Equal("Pasif", hepsi.Last().DurumMetni);
    }

    [Fact]
    public async Task F32_Liste_Aktifleri_Once_Eczaciyi_Kalfadan_Once_Siralar()
    {
        KullaniciEkle("kalfa.biri", Rol.Kalfa);
        KullaniciEkle("muhasebe.biri", Rol.Muhasebeci);

        var liste = await _servis.ListeleAsync();

        Assert.Equal([Rol.Eczaci, Rol.Kalfa, Rol.Muhasebeci], liste.Select(s => s.Rol));
    }

    [Theory]
    [InlineData(Rol.Kalfa)]
    [InlineData(Rol.Muhasebeci)]
    public async Task F32_Kalfa_Ve_Muhasebeci_Kullanici_Yonetimi_Yapamaz(Rol rol)
    {
        var hedef = KullaniciEkle("hedef.kisi");
        BaskaRolleOturumAc(rol);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => _servis.ListeleAsync());
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => _servis.EkleAsync(YeniBilgi()));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => _servis.SilAsync(hedef.Id));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => _servis.AktiflestirAsync(hedef.Id));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => _servis.ParolaSifirlaAsync(hedef.Id, "Yeni12345", "Yeni12345"));

        Assert.True(hedef.Aktif);
        Assert.Equal(2, _kullanicilar.Kullanicilar.Count);
        Assert.Empty(_denetim.Kayitlar);
        Assert.Equal(0, _yonetim.SilmeSayisi);
    }

    [Fact]
    public async Task F32_Oturum_Yokken_Kullanici_Yonetimi_Giris_Gerektirir()
    {
        _oturum.Kapat();

        var hata = await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => _servis.ListeleAsync());

        Assert.False(hata.OturumAcikMi);
        Assert.Equal(Yetki.KullaniciYonetimi, hata.Yetki);
    }
}
