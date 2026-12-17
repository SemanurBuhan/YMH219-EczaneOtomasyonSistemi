using Liganta.Core.Kimlik;

namespace Liganta.Tests.Kimlik;

public class ParolaKuraliTestleri
{
    [Theory]
    [InlineData("Parola1234")]
    [InlineData("abcdefg1")]
    [InlineData("Şifre2026Çok")]
    public void F21_Uygun_Parola_Gecerlidir(string parola)
    {
        Assert.True(ParolaKurali.UygunMu(parola));
        Assert.True(ParolaKurali.Dogrula(parola).GecerliMi);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void F21_Bos_Parola_Reddedilir_Ve_Mesaj_Parola_Alanina_Baglanir(string? parola)
    {
        var sonuc = ParolaKurali.Dogrula(parola);

        Assert.False(sonuc.GecerliMi);
        Assert.Contains("boş", sonuc.IlkHata(ParolaKurali.VarsayilanAlanAdi));
    }

    [Fact]
    public void F21_Kisa_Parola_Reddedilir()
    {
        var sonuc = ParolaKurali.Dogrula("abc1");

        Assert.Contains("en az 8", sonuc.IlkHata("Parola"));
    }

    [Fact]
    public void F21_Rakamsiz_Parola_Reddedilir()
    {
        var sonuc = ParolaKurali.Dogrula("sadeceharfler");

        Assert.Contains("rakam", sonuc.IlkHata("Parola"));
    }

    [Fact]
    public void F21_Harfsiz_Parola_Reddedilir()
    {
        var sonuc = ParolaKurali.Dogrula("1234567890");

        Assert.Contains("harf", sonuc.IlkHata("Parola"));
    }

    [Fact]
    public void F21_Cok_Uzun_Parola_Reddedilir()
    {
        var sonuc = ParolaKurali.Dogrula(new string('a', ParolaKurali.EnFazlaUzunluk) + "1");

        Assert.Contains("en fazla", sonuc.IlkHata("Parola"));
    }

    [Fact]
    public void F21_Sinir_Uzunluklari_Gecerlidir()
    {
        Assert.True(ParolaKurali.UygunMu("abcdefg1"));
        Assert.True(ParolaKurali.UygunMu(new string('a', ParolaKurali.EnFazlaUzunluk - 1) + "1"));
    }

    [Fact]
    public void F21_Ozel_Alan_Adi_Kullanilabilir()
    {
        var sonuc = ParolaKurali.Dogrula("kisa", "YeniParola");

        Assert.False(sonuc.AlanGecerliMi("YeniParola"));
        Assert.True(sonuc.AlanGecerliMi("Parola"));
    }

    [Fact]
    public void F21_Birden_Cok_Kural_Ayni_Anda_Raporlanir()
    {
        var sonuc = ParolaKurali.Dogrula("abc");

        Assert.True(sonuc.Hatalar.Count >= 2);
    }
}
