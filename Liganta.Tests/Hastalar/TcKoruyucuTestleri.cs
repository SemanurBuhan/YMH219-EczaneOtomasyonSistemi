using Liganta.Core.Hastalar;

namespace Liganta.Tests.Hastalar;

public class TcKoruyucuTestleri
{
    private static readonly byte[] Anahtar = Enumerable.Range(1, TcKoruyucu.AnahtarUzunlugu).Select(i => (byte)i).ToArray();
    private static readonly TcKimlikNo Tc = TcKimlikNo.Olustur("10000000146");

    [Fact]
    public void Sifrelenen_Tc_Duz_Metin_Icermez_Ve_Geri_Cozulur()
    {
        var koruyucu = new TcKoruyucu(Anahtar);

        var sifreli = koruyucu.Sifrele(Tc);

        Assert.DoesNotContain(Tc.Deger, sifreli);
        Assert.Equal(Tc, koruyucu.Coz(sifreli));
    }

    [Fact]
    public void Ayni_Tc_Her_Seferinde_Farkli_Sifrelenir_Ama_Ozeti_Sabittir()
    {
        var koruyucu = new TcKoruyucu(Anahtar);

        Assert.NotEqual(koruyucu.Sifrele(Tc), koruyucu.Sifrele(Tc));
        Assert.Equal(koruyucu.Ozet(Tc), koruyucu.Ozet(Tc));
        Assert.Equal(64, koruyucu.Ozet(Tc).Length);
    }

    [Fact]
    public void Baska_Anahtarla_Cozme_Anlasilir_Hata_Verir()
    {
        var sifreli = new TcKoruyucu(Anahtar).Sifrele(Tc);
        var baska = new TcKoruyucu(Anahtar.Select(b => (byte)(b + 1)).ToArray());

        Assert.Throws<HastaHatasi>(() => baska.Coz(sifreli));
        Assert.NotEqual(new TcKoruyucu(Anahtar).Ozet(Tc), baska.Ozet(Tc));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("kisa")]
    [InlineData("AAAA")]
    public void Eksik_Ya_Da_Gecersiz_Anahtar_Reddedilir(string? anahtar)
    {
        Assert.Throws<HastaHatasi>(() => TcKoruyucu.Base64Anahtardan(anahtar));
    }

    [Fact]
    public void Anahtarsiz_Koruyucu_Kullanilinca_Ne_Yapilacagini_Soyler()
    {
        var hata = Assert.Throws<HastaHatasi>(() => new AnahtarsizTcKoruyucu().Ozet(Tc));

        Assert.Contains("User Secrets", hata.Message);
    }
}
