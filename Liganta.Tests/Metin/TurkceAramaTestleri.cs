using System.Globalization;
using Liganta.Core.Metin;

namespace Liganta.Tests.Metin;

public sealed class TurkceAramaTestleri
{
    public static TheoryData<string, string> Bulunanlar => new()
    {
        { "ASPIRIN 100 MG 20 TABLET", "aspirin" },
        { "ASPİRİN 100 MG 20 TABLET", "aspirin" },
        { "Aspirin 100 mg", "ASPİRİN" },
        { "Aspirin 100 mg", "ASPIRIN" },
        { "İbuprofen 400 mg", "ibu" },
        { "ibuprofen 400 mg", "İBU" },
        { "IBUPROFEN 400 MG", "ıbu" },
        { "Işık Jel", "ışık" },
        { "Işık Jel", "IŞIK" },
        { "Işık Jel", "işık" },
        { "Çörekotu Yağı", "ÇÖREK" },
        { "ŞAMPUAN ğ", "şampuan Ğ" },
        { "Bebek Kremi 😀", "😀" },
        { "50% indirimli krem", "%" },
        { "Parol 500 mg", "  parol  " }
    };

    [Theory]
    [MemberData(nameof(Bulunanlar))]
    public void Turkce_I_Ve_Buyuk_Kucuk_Harf_Farki_Aramada_Engel_Olmaz(string ad, string aranan)
    {
        foreach (var kultur in new[] { "tr-TR", "en-US", "" })
        {
            var onceki = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(kultur);
            try
            {
                Assert.True(TurkceArama.Iceriyor(ad, aranan), $"'{aranan}' '{ad}' içinde bulunamadı ({kultur}).");
            }
            finally
            {
                CultureInfo.CurrentCulture = onceki;
            }
        }
    }

    [Theory]
    [InlineData("Parol 500 mg", "%")]
    [InlineData("Parol 500 mg", "_")]
    [InlineData("Parol 500 mg", "'; DROP TABLE katalog.urunler; --")]
    [InlineData("Parol 500 mg", "parolx")]
    [InlineData("Şampuan", "sampuan")]
    public void Adda_Gecmeyen_Metin_Ozel_Karakter_Olsa_Da_Bulunmaz(string ad, string aranan)
    {
        Assert.False(TurkceArama.Iceriyor(ad, aranan));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Bos_Arama_Her_Seyi_Gosterir(string? aranan)
    {
        Assert.True(TurkceArama.Iceriyor("Parol 500 mg", aranan));
    }

    [Fact]
    public void Turkce_Alfabe_Sirasiyla_Siralanir()
    {
        string[] karisik = ["Zeytinyağı", "Şampuan", "Su", "İlaç", "Ilık su", "Çay", "Cüzdan", "Öksürük", "Oksijen", "Ğ harfi", "Gazlı bez", "Üzüm", "Ufak"];

        var sirali = karisik.Order(TurkceArama.Siralayici).ToArray();

        Assert.Equal(["Cüzdan", "Çay", "Gazlı bez", "Ğ harfi", "Ilık su", "İlaç", "Oksijen", "Öksürük", "Su", "Şampuan", "Ufak", "Üzüm", "Zeytinyağı"], sirali);
    }
}
