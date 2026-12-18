using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Kimlik;

public class KullaniciKilitTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 18, 10, 0, 0);

    private static Kullanici Yeni() => KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "kilit.deneme");

    private static void HataliDene(Kullanici kullanici, int kez, DateTime zaman)
    {
        for (var i = 0; i < kez; i++)
        {
            kullanici.HataliGirisKaydet(zaman);
        }
    }

    [Fact]
    public void F34_Yeni_Kullanici_Kilitli_Degildir_Ve_Bes_Hakki_Vardir()
    {
        var kullanici = Yeni();

        Assert.False(kullanici.KilitliMi(Simdi));
        Assert.Equal(0, kullanici.HataliGirisSayisi);
        Assert.Null(kullanici.KilitBitisZamani);
        Assert.Equal(5, kullanici.KalanDenemeHakki(Simdi));
    }

    [Fact]
    public void F34_Dort_Hatali_Denemede_Kilit_Yoktur_Bir_Hak_Kalir()
    {
        var kullanici = Yeni();

        HataliDene(kullanici, 4, Simdi);

        Assert.False(kullanici.KilitliMi(Simdi));
        Assert.Equal(4, kullanici.HataliGirisSayisi);
        Assert.Equal(1, kullanici.KalanDenemeHakki(Simdi));
        Assert.Equal(TimeSpan.Zero, kullanici.KalanKilitSuresi(Simdi));
    }

    [Fact]
    public void F34_Dort_Denemeye_Kadar_HataliGirisKaydet_Kilitlenmedi_Der()
    {
        var kullanici = Yeni();

        for (var i = 1; i <= 4; i++)
        {
            Assert.False(kullanici.HataliGirisKaydet(Simdi));
        }
    }

    [Fact]
    public void F34_Besinci_Hatali_Denemede_Kilitlenir()
    {
        var kullanici = Yeni();
        HataliDene(kullanici, 4, Simdi);

        var kilitlendi = kullanici.HataliGirisKaydet(Simdi);

        Assert.True(kilitlendi);
        Assert.True(kullanici.KilitliMi(Simdi));
        Assert.Equal(Simdi.AddMinutes(5), kullanici.KilitBitisZamani);
        Assert.Equal(0, kullanici.KalanDenemeHakki(Simdi));
        Assert.Equal(TimeSpan.FromMinutes(5), kullanici.KalanKilitSuresi(Simdi));
    }

    [Fact]
    public void F34_Kilit_Suresi_Bes_Dakikadir()
    {
        Assert.Equal(5, Kullanici.EnFazlaHataliGiris);
        Assert.Equal(5, Kullanici.KilitDakikasi);
        Assert.Equal(TimeSpan.FromMinutes(5), Kullanici.KilitSuresi);
    }

    [Fact]
    public void F34_Kilitliyken_Kalan_Sure_Zamanla_Azalir()
    {
        var kullanici = Yeni();
        HataliDene(kullanici, 5, Simdi);

        Assert.Equal(TimeSpan.FromMinutes(3), kullanici.KalanKilitSuresi(Simdi.AddMinutes(2)));
        Assert.True(kullanici.KilitliMi(Simdi.AddMinutes(4).AddSeconds(59)));
    }

    [Fact]
    public void F34_Kilitliyken_Yeni_Hatali_Deneme_Sayaci_Ve_Bitis_Zamanini_Degistirmez()
    {
        var kullanici = Yeni();
        HataliDene(kullanici, 5, Simdi);
        var bitis = kullanici.KilitBitisZamani;

        var sonuc = kullanici.HataliGirisKaydet(Simdi.AddMinutes(1));

        Assert.False(sonuc);
        Assert.Equal(5, kullanici.HataliGirisSayisi);
        Assert.Equal(bitis, kullanici.KilitBitisZamani);
    }

    [Fact]
    public void F34_Bes_Dakika_Sonra_Kilit_Acilir_Ve_Hak_Yenilenir()
    {
        var kullanici = Yeni();
        HataliDene(kullanici, 5, Simdi);
        var sonra = Simdi.AddMinutes(5);

        Assert.False(kullanici.KilitliMi(sonra));
        Assert.Equal(TimeSpan.Zero, kullanici.KalanKilitSuresi(sonra));
        Assert.Equal(5, kullanici.KalanDenemeHakki(sonra));
    }

    [Fact]
    public void F34_Kilit_Bittikten_Sonraki_Ilk_Hatali_Deneme_Sayaci_Sifirdan_Baslatir()
    {
        var kullanici = Yeni();
        HataliDene(kullanici, 5, Simdi);
        var sonra = Simdi.AddMinutes(6);

        var kilitlendi = kullanici.HataliGirisKaydet(sonra);

        Assert.False(kilitlendi);
        Assert.Equal(1, kullanici.HataliGirisSayisi);
        Assert.Null(kullanici.KilitBitisZamani);
        Assert.Equal(4, kullanici.KalanDenemeHakki(sonra));
    }

    [Fact]
    public void F34_Kilit_Bittikten_Sonra_Bes_Yeni_Hata_Tekrar_Kilitler()
    {
        var kullanici = Yeni();
        HataliDene(kullanici, 5, Simdi);
        var sonra = Simdi.AddMinutes(6);

        HataliDene(kullanici, 4, sonra);
        var kilitlendi = kullanici.HataliGirisKaydet(sonra);

        Assert.True(kilitlendi);
        Assert.Equal(sonra.AddMinutes(5), kullanici.KilitBitisZamani);
    }

    [Fact]
    public void F34_KilidiAc_Sayaci_Ve_Bitis_Zamanini_Sifirlar()
    {
        var kullanici = Yeni();
        HataliDene(kullanici, 5, Simdi);

        kullanici.KilidiAc();

        Assert.Equal(0, kullanici.HataliGirisSayisi);
        Assert.Null(kullanici.KilitBitisZamani);
        Assert.False(kullanici.KilitliMi(Simdi));
        Assert.Equal(5, kullanici.KalanDenemeHakki(Simdi));
    }

    [Fact]
    public void F34_KilidiAc_Kilitsiz_Kullanicida_Hata_Vermez()
    {
        var kullanici = Yeni();
        HataliDene(kullanici, 2, Simdi);

        kullanici.KilidiAc();

        Assert.Equal(0, kullanici.HataliGirisSayisi);
    }

    [Fact]
    public void F34_Basarili_Giris_Kaydi_Hatali_Sayaci_Sifirlar()
    {
        var kullanici = Yeni();
        HataliDene(kullanici, 3, Simdi);

        kullanici.GirisKaydet(Simdi.AddMinutes(1));

        Assert.Equal(0, kullanici.HataliGirisSayisi);
        Assert.Equal(Simdi.AddMinutes(1), kullanici.SonGirisTarihi);
    }

    [Fact]
    public void F34_Kilitliyken_Giris_Kaydedilemez()
    {
        var kullanici = Yeni();
        HataliDene(kullanici, 5, Simdi);

        Assert.Throws<InvalidOperationException>(() => kullanici.GirisKaydet(Simdi.AddMinutes(1)));
        Assert.Null(kullanici.SonGirisTarihi);
    }

    [Fact]
    public void F34_Kilit_Bitince_Giris_Kaydedilebilir()
    {
        var kullanici = Yeni();
        HataliDene(kullanici, 5, Simdi);

        kullanici.GirisKaydet(Simdi.AddMinutes(5));

        Assert.Equal(Simdi.AddMinutes(5), kullanici.SonGirisTarihi);
        Assert.Null(kullanici.KilitBitisZamani);
    }

    [Fact]
    public void F34_Sahte_Saatle_Kilit_Ilerleyen_Zamanla_Acilir()
    {
        var kullanici = Yeni();
        var kilitAni = new SabitSaat(Simdi).GetUtcNow().UtcDateTime;
        HataliDene(kullanici, 5, kilitAni);

        var dortDakikaSonra = new SabitSaat(Simdi.AddMinutes(4)).GetUtcNow().UtcDateTime;
        var altiDakikaSonra = new SabitSaat(Simdi.AddMinutes(6)).GetUtcNow().UtcDateTime;

        Assert.True(kullanici.KilitliMi(dortDakikaSonra));
        Assert.False(kullanici.KilitliMi(altiDakikaSonra));
    }
}
