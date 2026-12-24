using System.Text.RegularExpressions;
using Liganta.Core.DisSistemler;
using Liganta.Core.Urunler;
using Liganta.Data.Demo;

namespace Liganta.Tests.Veri;

public sealed class DemoUrunKataloguTestleri
{
    [Theory]
    [InlineData("Koldan Ölçer Tansiyon Aleti", 1200, 2500)]
    [InlineData("Bilekten Ölçer Tansiyon Aleti", 900, 1800)]
    [InlineData("Nebulizatör", 1300, 2600)]
    [InlineData("Alın Ateş Ölçeri", 800, 1600)]
    [InlineData("Kulak Tıkacı", 40, 200)]
    [InlineData("Yara Bandı", 30, 100)]
    [InlineData("Bebek Bezi", 300, 500)]
    [InlineData("Islak Mendil", 40, 100)]
    [InlineData("Güneş", 400, 800)]
    [InlineData("Serum", 100, 800)]
    [InlineData("Kolonya", 80, 200)]
    [InlineData("Maske", 80, 300)]
    public void Ilac_Disi_Urunun_Ornek_Fiyati_Turune_Uygun(string tur, int enAz, int enCok)
    {
        var urunler = DemoUrunKatalogu.IlacDisiUrunler.Where(u => u.Ad.Contains(tur, StringComparison.Ordinal)).ToList();

        Assert.NotEmpty(urunler);
        Assert.All(urunler, u => Assert.True(u.Fiyat >= enAz && u.Fiyat <= enCok, $"{u.Ad}: {u.Fiyat}"));
    }

    [Fact]
    public void Ilac_Adlari_Buyuk_Harfle_Baslar_Ve_Bicimi_Duzgun()
    {
        var bozuk = new Regex(@"^\p{Ll}|^\S*-\p{Ll}|yumusak|kapsul|\bi\.u|\s/|/\s|\d(mg|ml|mcg|gr|g)\b|\(\s|\s\)|\s\s|\s\.|\d\.\d{1,2}(?!\d)", RegexOptions.CultureInvariant);
        var ihlaller = DemoUrunKatalogu.Ilaclar.Select(i => i.Ad).Where(ad => bozuk.IsMatch(ad)).ToList();

        Assert.True(ihlaller.Count == 0, string.Join("\n", ihlaller));
        Assert.Equal(DemoUrunKatalogu.Ilaclar.Count, DemoUrunKatalogu.Ilaclar.Select(i => i.Ad).Distinct().Count());
    }

    [Fact]
    public void Demo_Recetelerindeki_Ilac_Adlari_Katalogdaki_Adlarla_Ayni()
    {
        var adlar = DemoUrunKatalogu.Ilaclar.Select(i => i.Ad).ToHashSet();

        Assert.All(DemoEReceteleri.IlacAdlari, ad => Assert.Contains(ad, adlar));
    }

    [Fact]
    public void Ilac_Disi_Urunlerde_Cihazlar_Sarf_Malzemesinden_Pahali()
    {
        var medikal = DemoUrunKatalogu.IlacDisiUrunler.Where(u => u.Kategori == UrunKategorisi.MedikalMalzeme).ToList();
        var cihazlar = medikal.Where(u => u.Ad.Contains("Aleti") || u.Ad.Contains("Cihazı") || u.Ad.Contains("Oksimetre")).ToList();
        var sarf = medikal.Where(u => u.Ad.Contains("Bandı") || u.Ad.Contains("Gazlı") || u.Ad.Contains("Mendil") || u.Ad.Contains("Flaster")).ToList();

        Assert.True(cihazlar.Min(u => u.Fiyat) > sarf.Max(u => u.Fiyat) * 3);
        Assert.All(DemoUrunKatalogu.IlacDisiUrunler, u => Assert.InRange(u.Fiyat, 30m, 2000m));
    }

    [Theory]
    [InlineData("Oksuruk")]
    [InlineData("Surubu")]
    [InlineData("inhibitor ")]
    [InlineData("faktor")]
    [InlineData("Sulf")]
    [InlineData("Ibuprofen")]
    [InlineData("antibiotiks")]
    [InlineData(" of ")]
    public void Ilac_Ve_Etken_Madde_Adlarinda_Eksik_Turkce_Harf_Kalmaz(string yanlis)
    {
        Assert.DoesNotContain(DemoUrunKatalogu.Ilaclar, i => $"{i.Ad} {i.EtkenMadde} ".Contains(yanlis, StringComparison.Ordinal));
    }
}
