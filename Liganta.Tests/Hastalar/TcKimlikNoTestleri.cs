using Liganta.Core.Hastalar;

namespace Liganta.Tests.Hastalar;

public class TcKimlikNoTestleri
{
    [Theory]
    [InlineData("10000000146")]
    [InlineData("100 000 001 46")]
    [InlineData("  10000000146  ")]
    public void F40_Gecerli_Tc_Kabul_Edilir(string metin)
    {
        var tc = TcKimlikNo.Olustur(metin);

        Assert.Equal("10000000146", tc.Deger);
        Assert.True(TcKimlikNo.GecerliMi(metin));
    }

    [Theory]
    [InlineData("01000000146")]
    [InlineData("00000000000")]
    [InlineData("1000000014")]
    [InlineData("100000001466")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1000000014a")]
    [InlineData("10000000147")]
    [InlineData("10000000156")]
    [InlineData("11111111111")]
    public void F40_Gecersiz_Tc_Reddedilir(string metin)
    {
        Assert.False(TcKimlikNo.GecerliMi(metin));
        Assert.Throws<HastaHatasi>(() => TcKimlikNo.Olustur(metin));
    }

    [Fact]
    public void F40_Bos_Tc_Reddedilir()
    {
        Assert.False(TcKimlikNo.TryOlustur(null, out var tc, out var sorun));
        Assert.Null(tc);
        Assert.False(string.IsNullOrWhiteSpace(sorun));
    }

    [Fact]
    public void F40_Sifirla_Baslayan_Tc_Icin_Sorun_Mesaji_Sifir_Der()
    {
        TcKimlikNo.TryOlustur("01000000146", out _, out var sorun);

        Assert.Contains("0 ile başlamaz", sorun);
    }

    [Fact]
    public void F40_Yanlis_Kontrol_Hanesi_Icin_Sorun_Mesaji_Gecersiz_Der()
    {
        TcKimlikNo.TryOlustur("10000000147", out _, out var sorun);

        Assert.Contains("geçersiz", sorun);
    }

    [Fact]
    public void F40_Maske_Ilk_Uc_Ve_Son_Iki_Haneyi_Gosterir()
    {
        var tc = TcKimlikNo.Olustur("10000000146");

        Assert.Equal("100******46", tc.Maskeli);
        Assert.Equal("100******46", tc.ToString());
        Assert.DoesNotContain("0000", tc.ToString());
    }

    [Fact]
    public void F40_Ayni_Tc_Esit_Sayilir()
    {
        Assert.Equal(TcKimlikNo.Olustur("10000000146"), TcKimlikNo.Olustur("100 0000 0146"));
    }
}
