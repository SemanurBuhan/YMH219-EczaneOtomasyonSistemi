using System.Globalization;
using Liganta.Core.Kimlik;

namespace Liganta.Tests.Kimlik;

public sealed class KullaniciAdiTestleri
{
    [Theory]
    [InlineData("ismail.isik", "ismail.isik")]
    [InlineData("ISMAIL.ISIK", "ismail.isik")]
    [InlineData("İSMAİL.ISIK", "ismail.isik")]
    [InlineData("İsmail.Işık", "ismail.isik")]
    [InlineData("Ayşe.Çağlar", "ayse.caglar")]
    [InlineData("GÜLŞEN.ÖZDOĞAN", "gulsen.ozdogan")]
    [InlineData("ışıl.ünlü", "isil.unlu")]
    [InlineData("  Ayse.Yilmaz \t", "ayse.yilmaz")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void Caps_Lock_Acik_Turkce_Klavyeyle_Yazilan_Ad_Her_Kulturde_Ayni_Bicime_Getirilir(string? yazilan, string beklenen)
    {
        foreach (var kultur in new[] { "tr-TR", "en-US", "" })
        {
            var onceki = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(kultur);
            try
            {
                Assert.Equal(beklenen, Kullanici.KullaniciAdiNormallestir(yazilan));
            }
            finally
            {
                CultureInfo.CurrentCulture = onceki;
            }
        }
    }

    [Theory]
    [InlineData("İSMAİL")]
    [InlineData("AYSE.YİLMAZ")]
    [InlineData("ısmail")]
    [InlineData("ayşe")]
    [InlineData("çiğdem")]
    [InlineData("Öykü.Güneş")]
    public void Buyuk_Turkce_I_Iceren_Ad_Gecerli_Sayilir(string yazilan)
    {
        Assert.Null(Kullanici.KullaniciAdiHatasi(yazilan));
    }

    [Theory]
    [InlineData("ayse😀")]
    [InlineData("ayşe yılmaz")]
    [InlineData("josé")]
    [InlineData("'; DROP TABLE kimlik.kullanicilar; --")]
    public void Turkce_Kucuk_Harf_Emoji_Ya_Da_Sql_Iceren_Ad_Yol_Gosteren_Mesajla_Reddedilir(string yazilan)
    {
        var hata = Kullanici.KullaniciAdiHatasi(yazilan);

        Assert.NotNull(hata);
        Assert.Contains("Örnek", hata);
    }

    [Fact]
    public void Turkce_Harfli_Yazilan_Ad_Sadelestirilerek_Kaydedilir_Ad_Soyad_Degismez()
    {
        var kullanici = new Kullanici("Işıl.Çağlar", "Işıl Çağlar", Rol.Kalfa, Liganta.Tests.Sahteler.KimlikYardimcisi.HizliOzetleyici.Ozetle("Deneme2026"), new DateTime(2026, 12, 19));

        Assert.Equal("isil.caglar", kullanici.KullaniciAdi);
        Assert.Equal("Işıl Çağlar", kullanici.AdSoyad);
    }

    [Theory]
    [InlineData("eczaci")]
    [InlineData("kalfa")]
    [InlineData("muhasebeci")]
    public void Demo_Kullanici_Adlari_Sadelestirmeden_Sonra_Ayni_Kalir(string ad)
    {
        Assert.Equal(ad, Kullanici.KullaniciAdiNormallestir(ad));
    }
}
