using Liganta.Core.Hastalar;

namespace Liganta.Tests.Hastalar;

public class TelefonNumarasiTestleri
{
    [Theory]
    [InlineData("532 123 45 67")]
    [InlineData("0532 123 45 67")]
    [InlineData("+90 532 123 45 67")]
    [InlineData("+905321234567")]
    [InlineData("905321234567")]
    [InlineData("(0532) 123-45-67")]
    public void F41_Onek_Ne_Olursa_Olsun_Ayni_Numara_Cikar(string metin)
    {
        Assert.Equal("5321234567", TelefonNumarasi.Olustur(metin).Deger);
    }

    [Theory]
    [InlineData("0212 123 45 67")]
    [InlineData("212 123 45 67")]
    public void F41_Sabit_Hat_Kabul_Edilir_Ama_Cep_Degildir(string metin)
    {
        Assert.False(TelefonNumarasi.Olustur(metin).CepMi);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345")]
    [InlineData("0132 123 45 67")]
    [InlineData("1321234567")]
    [InlineData("0032 123 45 67")]
    [InlineData("53212345678")]
    [InlineData("532 123 45")]
    [InlineData("abcdefghij")]
    public void F41_Gecersiz_Telefon_Reddedilir(string metin)
    {
        Assert.Throws<HastaHatasi>(() => TelefonNumarasi.Olustur(metin));
    }

    [Fact]
    public void F41_Bos_Telefon_Reddedilir()
    {
        Assert.Throws<HastaHatasi>(() => TelefonNumarasi.Olustur(null));
    }

    [Fact]
    public void F41_Bicim_Ve_Maske()
    {
        var telefon = TelefonNumarasi.Olustur("+90 532 123 45 67");

        Assert.Equal("0(532) 123 45 67", telefon.Bicimli);
        Assert.Equal("0(532) *** ** 67", telefon.Maskeli);
        Assert.True(telefon.CepMi);
    }
}
