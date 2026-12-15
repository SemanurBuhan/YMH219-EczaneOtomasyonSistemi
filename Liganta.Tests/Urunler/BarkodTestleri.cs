using Liganta.Core.Urunler;

namespace Liganta.Tests.Urunler;

public class BarkodTestleri
{
    [Theory]
    [InlineData("96385074")]
    [InlineData("036000291452")]
    [InlineData("8699504010015")]
    [InlineData("4006381333931")]
    [InlineData("10614141000415")]
    public void Gecerli_Gtin_Kabul_Edilir(string deger)
    {
        var barkod = new Barkod(deger);

        Assert.Equal(deger, barkod.Deger);
        Assert.True(Barkod.GecerliMi(deger));
    }

    [Theory]
    [InlineData("8699504010012")]
    [InlineData("96385075")]
    [InlineData("036000291453")]
    [InlineData("10614141000416")]
    public void Yanlis_Kontrol_Hanesi_Reddedilir(string deger)
    {
        Assert.Throws<ArgumentException>(() => new Barkod(deger));
        Assert.False(Barkod.GecerliMi(deger));
    }

    [Theory]
    [InlineData("86995040100A5")]
    [InlineData("8699-504010015")]
    [InlineData("86995 4010015")]
    [InlineData("8699504010,15")]
    public void Rakam_Disi_Karakter_Reddedilir(string deger)
    {
        Assert.Throws<ArgumentException>(() => new Barkod(deger));
        Assert.False(Barkod.GecerliMi(deger));
    }

    [Theory]
    [InlineData("1")]
    [InlineData("9638507")]
    [InlineData("969504010015")]
    [InlineData("869950401001")]
    [InlineData("08699504010015000")]
    [InlineData("123456789")]
    [InlineData("12345678901")]
    public void Yanlis_Uzunluk_Reddedilir(string deger)
    {
        Assert.Throws<ArgumentException>(() => new Barkod(deger));
        Assert.False(Barkod.GecerliMi(deger));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Bos_Ya_Da_Bosluk_Reddedilir(string deger)
    {
        Assert.Throws<ArgumentException>(() => new Barkod(deger));
        Assert.False(Barkod.GecerliMi(deger));
        Assert.False(Barkod.TryOlustur(deger, out var barkod));
        Assert.Null(barkod);
    }

    [Fact]
    public void Null_Deger_Olusturucuda_ArgumentNullException_Firlatir()
    {
        Assert.Throws<ArgumentNullException>(() => new Barkod(null!));
    }

    [Fact]
    public void Null_Deger_GecerliMi_Ve_TryOlustur_Icin_Gecersizdir()
    {
        Assert.False(Barkod.GecerliMi(null));
        Assert.False(Barkod.TryOlustur(null, out var barkod));
        Assert.Null(barkod);
    }

    [Theory]
    [InlineData("  8699504010015", "8699504010015")]
    [InlineData("8699504010015  ", "8699504010015")]
    [InlineData("\t96385074\n", "96385074")]
    public void Bastaki_Ve_Sondaki_Bosluklar_Kirpilir(string girdi, string beklenen)
    {
        var barkod = new Barkod(girdi);

        Assert.Equal(beklenen, barkod.Deger);
        Assert.True(Barkod.GecerliMi(girdi));
    }

    [Theory]
    [InlineData("9638507", 4)]
    [InlineData("03600029145", 2)]
    [InlineData("869950401001", 5)]
    [InlineData("400638133393", 1)]
    [InlineData("1061414100041", 5)]
    [InlineData("0", 0)]
    public void KontrolHanesiHesapla_Dogru_Haneyi_Verir(string rakamlar, int beklenen)
    {
        Assert.Equal(beklenen, Barkod.KontrolHanesiHesapla(rakamlar));
    }

    [Theory]
    [InlineData("")]
    [InlineData("12A4")]
    [InlineData("12 4")]
    public void KontrolHanesiHesapla_Gecersiz_Girdide_ArgumentException_Firlatir(string rakamlar)
    {
        Assert.Throws<ArgumentException>(() => Barkod.KontrolHanesiHesapla(rakamlar));
    }

    [Fact]
    public void KontrolHanesiHesapla_Null_Girdide_ArgumentNullException_Firlatir()
    {
        Assert.Throws<ArgumentNullException>(() => Barkod.KontrolHanesiHesapla(null!));
    }

    [Theory]
    [InlineData("8699504010015")]
    [InlineData("96385074")]
    public void KontrolHanesiHesapla_Gecerli_Barkodun_Son_Haneyle_Eslesir(string barkod)
    {
        var beklenen = barkod[^1] - '0';

        Assert.Equal(beklenen, Barkod.KontrolHanesiHesapla(barkod[..^1]));
    }

    [Fact]
    public void TryOlustur_Gecerli_Degerde_True_Doner()
    {
        var sonuc = Barkod.TryOlustur(" 8699504010015 ", out var barkod);

        Assert.True(sonuc);
        Assert.NotNull(barkod);
        Assert.Equal("8699504010015", barkod.Deger);
    }

    [Theory]
    [InlineData("8699504010012")]
    [InlineData("abc")]
    [InlineData("123")]
    public void TryOlustur_Gecersiz_Degerde_False_Doner_Ve_Istisna_Firlatmaz(string deger)
    {
        var sonuc = Barkod.TryOlustur(deger, out var barkod);

        Assert.False(sonuc);
        Assert.Null(barkod);
    }

    [Theory]
    [InlineData("96385074", "00000096385074")]
    [InlineData("036000291452", "00036000291452")]
    [InlineData("8699504010015", "08699504010015")]
    [InlineData("10614141000415", "10614141000415")]
    public void Gtin14_Soldan_Sifirla_14_Haneye_Tamamlanir(string deger, string beklenen)
    {
        Assert.Equal(beklenen, new Barkod(deger).Gtin14);
    }

    [Fact]
    public void Ayni_Degerli_Barkodlar_Esittir()
    {
        var birinci = new Barkod("8699504010015");
        var ikinci = new Barkod(" 8699504010015 ");

        Assert.True(birinci.Equals(ikinci));
        Assert.True(birinci.Equals((object)ikinci));
        Assert.True(birinci == ikinci);
        Assert.False(birinci != ikinci);
        Assert.Equal(birinci.GetHashCode(), ikinci.GetHashCode());
    }

    [Fact]
    public void Farkli_Degerli_Barkodlar_Esit_Degildir()
    {
        var birinci = new Barkod("8699504010015");
        var ikinci = new Barkod("4006381333931");

        Assert.False(birinci.Equals(ikinci));
        Assert.False(birinci == ikinci);
        Assert.True(birinci != ikinci);
    }

    [Fact]
    public void Esitlik_Operatoru_Null_Ile_Dogru_Calisir()
    {
        var barkod = new Barkod("8699504010015");
        Barkod? bos = null;
        Barkod? baskaBos = null;

        Assert.True(bos == baskaBos);
        Assert.False(barkod == bos);
        Assert.False(bos == barkod);
        Assert.True(barkod != bos);
        Assert.False(barkod.Equals(null));
        Assert.False(barkod.Equals((object?)"8699504010015"));
    }

    [Fact]
    public void Barkod_Hash_Kumesinde_Tek_Kayit_Olarak_Tutulur()
    {
        var kume = new HashSet<Barkod> { new("8699504010015"), new("8699504010015") };

        Assert.Single(kume);
    }

    [Fact]
    public void ToString_Degeri_Verir()
    {
        Assert.Equal("8699504010015", new Barkod("8699504010015").ToString());
    }
}
