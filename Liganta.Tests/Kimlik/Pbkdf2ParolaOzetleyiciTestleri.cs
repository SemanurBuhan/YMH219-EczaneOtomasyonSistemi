using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Kimlik;

public class Pbkdf2ParolaOzetleyiciTestleri
{
    private readonly Pbkdf2ParolaOzetleyici _ozetleyici = KimlikYardimcisi.HizliOzetleyici;

    [Fact]
    public void F21_Ayni_Parola_Iki_Kez_Farkli_Ozet_Uretir()
    {
        var birinci = _ozetleyici.Ozetle("Parola1234");
        var ikinci = _ozetleyici.Ozetle("Parola1234");

        Assert.NotEqual(birinci, ikinci);
        Assert.True(_ozetleyici.Dogrula("Parola1234", birinci));
        Assert.True(_ozetleyici.Dogrula("Parola1234", ikinci));
    }

    [Fact]
    public void F21_Dogru_Parola_Dogrulanir_Yanlis_Parola_Reddedilir()
    {
        var ozet = _ozetleyici.Ozetle("Parola1234");

        Assert.True(_ozetleyici.Dogrula("Parola1234", ozet));
        Assert.False(_ozetleyici.Dogrula("parola1234", ozet));
        Assert.False(_ozetleyici.Dogrula("Parola12345", ozet));
        Assert.False(_ozetleyici.Dogrula("", ozet));
    }

    [Fact]
    public void F21_Duz_Parola_Ozetin_Icinde_Gecmez()
    {
        var ozet = _ozetleyici.Ozetle("GizliParola99");

        Assert.DoesNotContain("GizliParola99", ozet);
        Assert.StartsWith(Pbkdf2ParolaOzetleyici.BicimOneki + "$", ozet);
    }

    [Theory]
    [InlineData("")]
    [InlineData("duz-parola")]
    [InlineData("PBKDF2-SHA256$100000$abc")]
    [InlineData("PBKDF2-SHA256$yuz$AAAA$BBBB")]
    [InlineData("MD5$100000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("PBKDF2-SHA256$100000$@@@@$@@@@")]
    public void F21_Bozuk_Bicimli_Ozet_Dogrulamada_Hata_Vermez_Yanlis_Doner(string ozet)
    {
        Assert.False(Pbkdf2ParolaOzetleyici.BicimGecerliMi(ozet));
        Assert.False(_ozetleyici.Dogrula("Parola1234", ozet));
    }

    [Fact]
    public void F21_Null_Ozet_Dogrulamada_Yanlis_Doner()
    {
        Assert.False(_ozetleyici.Dogrula("Parola1234", null!));
    }

    [Fact]
    public void F21_Tekrar_Sayisi_Cok_Dusuk_Ya_Da_Cok_Yuksek_Olamaz()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Pbkdf2ParolaOzetleyici(99_999));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Pbkdf2ParolaOzetleyici(Pbkdf2ParolaOzetleyici.EnFazlaTekrar + 1));
    }

    [Fact]
    public void F21_Bos_Parola_Ozetlenemez()
    {
        Assert.Throws<ArgumentException>(() => _ozetleyici.Ozetle(""));
    }

    [Fact]
    public void F21_Eski_Tekrarli_Ozet_Yeniden_Ozetlenmeli_Sayilir()
    {
        var eski = new Pbkdf2ParolaOzetleyici(100_000).Ozetle("Parola1234");
        var yeni = new Pbkdf2ParolaOzetleyici(120_000);

        Assert.True(yeni.YenidenOzetlenmeliMi(eski));
        Assert.False(yeni.YenidenOzetlenmeliMi(yeni.Ozetle("Parola1234")));
        Assert.True(yeni.YenidenOzetlenmeliMi("bozuk"));
        Assert.True(yeni.Dogrula("Parola1234", eski));
    }

    [Fact]
    public void F21_Kullanici_Duz_Parolayi_Ozet_Olarak_Kabul_Etmez()
    {
        Assert.Throws<ArgumentException>(() => new Kullanici("ayse.yilmaz", "Ayşe Yılmaz", Rol.Kalfa, "Parola1234", DateTime.UnixEpoch));
    }
}
