using System.Globalization;
using Liganta.Core.Kimlik;

namespace Liganta.Tests.Kimlik;

public sealed class KullaniciAdiTestleri
{
    [Theory]
    [InlineData("ismail.isik", "ismail.isik")]
    [InlineData("ISMAIL.ISIK", "ismail.isik")]
    [InlineData("İSMAİL.ISIK", "ismail.isik")]
    [InlineData("İsmail.Işik", "ismail.işik")]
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
    public void Buyuk_Turkce_I_Iceren_Ad_Gecerli_Sayilir(string yazilan)
    {
        Assert.Null(Kullanici.KullaniciAdiHatasi(yazilan));
    }

    [Theory]
    [InlineData("ısmail")]
    [InlineData("ayşe")]
    [InlineData("çiğdem")]
    [InlineData("ayse😀")]
    [InlineData("'; DROP TABLE kimlik.kullanicilar; --")]
    public void Turkce_Kucuk_Harf_Emoji_Ya_Da_Sql_Iceren_Ad_Yol_Gosteren_Mesajla_Reddedilir(string yazilan)
    {
        var hata = Kullanici.KullaniciAdiHatasi(yazilan);

        Assert.NotNull(hata);
        Assert.Contains("Örnek", hata);
    }
}
