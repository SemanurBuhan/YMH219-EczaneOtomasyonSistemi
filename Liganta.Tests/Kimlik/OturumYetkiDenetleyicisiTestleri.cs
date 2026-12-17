using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Kimlik;

public class OturumYetkiDenetleyicisiTestleri
{
    [Fact]
    public void F20_Oturum_Yokken_Gerektir_YetkisizIslemHatasi_Verir_Ve_Giris_Ister()
    {
        var denetleyici = new OturumYetkiDenetleyicisi(new OturumYoneticisi());

        var hata = Assert.Throws<YetkisizIslemHatasi>(() => denetleyici.Gerektir(Yetki.Satis));

        Assert.False(hata.OturumAcikMi);
        Assert.Equal(Yetki.Satis, hata.Yetki);
        Assert.Contains("giriş yapmalısınız", hata.Message);
        Assert.Contains("Satış", hata.Message);
        Assert.False(denetleyici.YetkisiVarMi(Yetki.Satis));
    }

    [Fact]
    public void F20_Yetki_Yokken_Gerektir_YetkisizIslemHatasi_Verir_Ve_Eczaciya_Yonlendirir()
    {
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        var denetleyici = new OturumYetkiDenetleyicisi(oturum);

        var hata = Assert.Throws<YetkisizIslemHatasi>(() => denetleyici.Gerektir(Yetki.FiyatOnayi));

        Assert.True(hata.OturumAcikMi);
        Assert.Contains("yetkiniz yok", hata.Message);
        Assert.Contains("Fiyat onayı", hata.Message);
        Assert.Contains("Eczacıya danışın", hata.Message);
    }

    [Fact]
    public void F20_Yetki_Varken_Gerektir_Hata_Vermez()
    {
        var denetleyici = new OturumYetkiDenetleyicisi(KimlikYardimcisi.OturumAc(Rol.Kalfa));

        var istisna = Record.Exception(() => denetleyici.Gerektir(Yetki.Satis));

        Assert.Null(istisna);
        Assert.True(denetleyici.YetkisiVarMi(Yetki.Satis));
    }

    [Fact]
    public void F20_Oturum_Kapaninca_Yetki_Aninda_Kalkar()
    {
        var oturum = KimlikYardimcisi.OturumAc(Rol.Eczaci);
        var denetleyici = new OturumYetkiDenetleyicisi(oturum);
        Assert.True(denetleyici.YetkisiVarMi(Yetki.Ayarlar));

        oturum.Kapat();

        Assert.False(denetleyici.YetkisiVarMi(Yetki.Ayarlar));
        Assert.Throws<YetkisizIslemHatasi>(() => denetleyici.Gerektir(Yetki.Ayarlar));
    }

    [Fact]
    public void F20_Rol_Degisince_Yeni_Rolun_Yetkileri_Gecerli_Olur()
    {
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        var denetleyici = new OturumYetkiDenetleyicisi(oturum);

        oturum.Baslat(KimlikYardimcisi.KullaniciOlustur(Rol.Muhasebeci, "muhasebe.deneme"), new DateTime(2026, 12, 17, 11, 0, 0));

        Assert.False(denetleyici.YetkisiVarMi(Yetki.Satis));
        Assert.True(denetleyici.YetkisiVarMi(Yetki.KasaRaporlari));
    }

    [Fact]
    public void F20_Null_Oturum_Reddedilir()
    {
        Assert.Throws<ArgumentNullException>(() => new OturumYetkiDenetleyicisi(null!));
    }

    [Fact]
    public void F20_Pasif_Kullanici_Icin_Oturum_Acilamaz()
    {
        var kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Eczaci);
        kullanici.Pasiflestir();

        Assert.Throws<InvalidOperationException>(() => new OturumYoneticisi().Baslat(kullanici, DateTime.UnixEpoch));
    }
}
