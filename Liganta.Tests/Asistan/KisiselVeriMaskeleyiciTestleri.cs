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
        var sonuc = KisiselVeriMaskeleyici.Maskele("ŞÜKRÜ IŞIK'ın ilacı ve şükrü ışık için not", ["Şükrü Işık"]);

        Assert.Equal("[hasta]'ın ilacı ve [hasta] için not", sonuc);
    }

    [Theory]
    [InlineData("Demir eksikliği için hangi ilaç?", "Ali Demir")]
    [InlineData("Kaya tuzu ile ilaç etkileşir mi?", "Ayşe Kaya")]
    [InlineData("Çelik stent takılan hastada aspirin", "Mehmet Çelik")]
    [InlineData("Işık hassasiyeti yapan ilaçlar", "Şükrü Işık")]
    public void Soyadi_Tek_Basina_Gecince_Gizlenmez(string metin, string hasta) =>
        Assert.Equal(metin, KisiselVeriMaskeleyici.Maskele(metin, [hasta]));

    [Fact]
    public void Uc_Parcali_Adda_Ilk_Ad_Ve_Soyadi_Birlikte_Gizlenir()
    {
        var sonuc = KisiselVeriMaskeleyici.Maskele("Ayşe Nur Kaya ve Ayşe Kaya aynı kişi, kaya tuzu değil", ["Ayşe Nur Kaya"]);

        Assert.Equal("[hasta] ve [hasta] aynı kişi, kaya tuzu değil", sonuc);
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
