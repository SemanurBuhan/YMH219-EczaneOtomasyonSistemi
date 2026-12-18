using System.Globalization;
using System.Text.RegularExpressions;
using Liganta.Core.Urunler;

namespace Liganta.Tests.Urunler;

public sealed class ParaBicimiTestleri
{
    [Theory]
    [InlineData("149911", "₺149.911,00")]
    [InlineData("149911.5", "₺149.911,50")]
    [InlineData("0", "₺0,00")]
    [InlineData("0.005", "₺0,01")]
    [InlineData("1234567.891", "₺1.234.567,89")]
    [InlineData("-5.5", "-₺5,50")]
    [InlineData("9999999999999999.99", "₺9.999.999.999.999.999,99")]
    public void Tutar_Her_Yerde_Lira_Isareti_Onde_Ve_Iki_Kurus_Hanesiyle_Yazilir(string tutar, string beklenen)
    {
        Assert.Equal(beklenen, Para.Metin(decimal.Parse(tutar, CultureInfo.InvariantCulture)));
    }

    [Theory]
    [InlineData("12.5", "+₺12,50")]
    [InlineData("-12.5", "-₺12,50")]
    [InlineData("0", "₺0,00")]
    public void Fark_Tutari_Isaretiyle_Ayni_Bicimde_Yazilir(string tutar, string beklenen)
    {
        Assert.Equal(beklenen, Para.IsaretliMetin(decimal.Parse(tutar, CultureInfo.InvariantCulture)));
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    [InlineData("")]
    public void Bilgisayarin_Dil_Ayari_Para_Bicimini_Degistirmez(string kultur)
    {
        var onceki = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(kultur);
            Assert.Equal("₺1.500,00", Para.Metin(1500m));
        }
        finally
        {
            CultureInfo.CurrentCulture = onceki;
        }
    }

    [Theory]
    [InlineData("1500", "₺1.500,00")]
    [InlineData("0.4", "₺0,40")]
    public void Tablo_Sutun_Bicimi_Metinle_Ayni_Sonucu_Verir(string tutar, string beklenen)
    {
        var deger = decimal.Parse(tutar, CultureInfo.InvariantCulture);
        Assert.Equal(beklenen, deger.ToString(Para.SutunBicimi, CultureInfo.GetCultureInfo("tr-TR")));
        Assert.Equal("+" + beklenen, deger.ToString(Para.IsaretliSutunBicimi, CultureInfo.GetCultureInfo("tr-TR")));
    }

    private static readonly Regex YasakBicim = new(
        "\"C0\"|\"C2\"|\"C\"|:C0\\}|:C2\\}|:N2\\}|\"N2\", Turkce\\) ?(TL|₺)|#,##0\\.00 ₺|[0-9}] TL\\b",
        RegexOptions.Compiled);

    [Fact]
    public void Kodda_Para_Bicimini_Kendi_Yazan_Yer_Kalmadi()
    {
        var kok = new DirectoryInfo(AppContext.BaseDirectory);
        while (kok is not null && !File.Exists(Path.Combine(kok.FullName, "Liganta.sln")))
        {
            kok = kok.Parent;
        }
        Assert.NotNull(kok);

        var ihlaller = new[] { "Liganta.Core", "Liganta.UI" }
            .SelectMany(p => Directory.EnumerateFiles(Path.Combine(kok.FullName, p), "*.cs", SearchOption.AllDirectories))
            .Where(d => !d.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !d.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .SelectMany(d => File.ReadLines(d).Select((satir, i) => (Dosya: Path.GetFileName(d), No: i + 1, Satir: satir)))
            .Where(s => YasakBicim.IsMatch(s.Satir))
            .Select(s => $"{s.Dosya}:{s.No}: {s.Satir.Trim()}")
            .ToList();

        Assert.True(ihlaller.Count == 0, "Para Para.Metin ya da Para.SutunBicimi ile yazılmalı:\n" + string.Join("\n", ihlaller));
    }
}
