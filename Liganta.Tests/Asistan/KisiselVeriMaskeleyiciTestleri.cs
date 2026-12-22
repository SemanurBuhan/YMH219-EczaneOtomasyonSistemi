using Liganta.Core.Asistan;

namespace Liganta.Tests.Asistan;

public class KisiselVeriMaskeleyiciTestleri
{
    [Theory]
    [InlineData("TC 12345678901 olan hasta", "TC [TC] olan hasta")]
    [InlineData("Telefonu 0532 123 45 67", "Telefonu [telefon]")]
    [InlineData("Telefonu 5321234567", "Telefonu [telefon]")]
    [InlineData("Telefonu +90 532-123-45-67", "Telefonu [telefon]")]
    [InlineData("Parol 500 mg 20 tablet", "Parol 500 mg 20 tablet")]
    public void Tc_Ve_Telefon_Gizlenir_Ilac_Bilgisi_Korunur(string metin, string beklenen) =>
        Assert.Equal(beklenen, KisiselVeriMaskeleyici.Maskele(metin));

    [Fact]
    public void Hasta_Adi_Buyuk_Kucuk_Harf_Ve_Ekten_Bagimsiz_Gizlenir()
    {
        var sonuc = KisiselVeriMaskeleyici.Maskele("ŞÜKRÜ IŞIK'ın ilacı ve Işık ailesi", ["Şükrü Işık"]);

        Assert.Equal("[hasta]'ın ilacı ve [hasta] ailesi", sonuc);
    }

    [Fact]
    public void Kelimenin_Ortasindaki_Ad_Gizlenmez()
    {
        var sonuc = KisiselVeriMaskeleyici.Maskele("Ademirsoy ilacı", ["Ali Demir"]);

        Assert.Equal("Ademirsoy ilacı", sonuc);
    }

    [Fact]
    public void Bos_Metin_Bos_Doner() =>
        Assert.Equal(string.Empty, KisiselVeriMaskeleyici.Maskele(null, ["Ali Veli"]));
}
