namespace Liganta.Tests.Arayuz;

public sealed class ListeAktarmaTestleri
{
    private static readonly string[] AktarilmayanSecimVeGirisTablolari =
    [
        "ElleRecetePenceresi",
        "ReceteKarsilamaEkrani",
        "SatisEkrani",
        "UrunSecmePenceresi"
    ];

    private static string ArayuzKlasoru()
    {
        var kok = new DirectoryInfo(AppContext.BaseDirectory);
        while (kok is not null && !File.Exists(Path.Combine(kok.FullName, "Liganta.sln")))
        {
            kok = kok.Parent;
        }
        Assert.NotNull(kok);
        return Path.Combine(kok.FullName, "Liganta.UI");
    }

    [Fact]
    public void Her_Liste_Excel_Ve_Pdf_Olarak_Aktarilabilir_E19()
    {
        var eksikler = Directory.EnumerateFiles(Path.Combine(ArayuzKlasoru(), "Ekranlar"), "*.cs", SearchOption.AllDirectories)
            .GroupBy(d => Path.GetFileName(d).Split('.')[0])
            .Select(g => (Ad: g.Key, Kod: string.Concat(g.Select(File.ReadAllText))))
            .Where(d => d.Kod.Contains("GridControl()", StringComparison.Ordinal) || d.Kod.Contains("GridControl _tablo = new", StringComparison.Ordinal))
            .Where(d => !AktarilmayanSecimVeGirisTablolari.Contains(d.Ad))
            .Where(d => !d.Kod.Contains("DisaAktarmaCubugu", StringComparison.Ordinal))
            .Select(d => d.Ad)
            .ToList();

        Assert.True(eksikler.Count == 0, "Aktarma düğmesi olmayan listeler: " + string.Join(", ", eksikler));
    }

    [Fact]
    public void Rapor_Ve_Sekme_Listeleri_Yetkiliye_Aktarmayi_Acar_E19()
    {
        var bolumler = Directory.EnumerateFiles(Path.Combine(ArayuzKlasoru(), "Ekranlar"), "*.cs", SearchOption.AllDirectories)
            .Where(d => File.ReadAllText(d).Contains(": TabloBolumu<", StringComparison.Ordinal))
            .Select(d => Path.GetFileNameWithoutExtension(d))
            .ToList();
        var katalog = string.Concat(Directory.EnumerateFiles(Path.Combine(ArayuzKlasoru(), "Menu"), "*.cs").Select(File.ReadAllText));
        var sade = string.Concat(katalog.Where(k => !char.IsWhiteSpace(k)));

        Assert.NotEmpty(bolumler);
        Assert.All(bolumler, b => Assert.Contains($"Aktarmali(new{b}(", sade));
    }

    [Theory]
    [InlineData("ReceteBasligi", "F4")]
    [InlineData("\"Perakende satış\"", "F5")]
    [InlineData("\"Sipariş ve alım\"", "F7")]
    public void Sik_Kullanilan_Ekranlar_Menude_Tek_Tusla_Acilir_E19(string baslik, string tus)
    {
        var katalog = File.ReadAllText(Path.Combine(ArayuzKlasoru(), "Menu", "EkranKatalogu.cs"));

        Assert.Contains(katalog.Split('\n'), s => s.Contains("new EkranKaydi(", StringComparison.Ordinal) && s.Contains(baslik, StringComparison.Ordinal) && s.Contains($"Keys.{tus}", StringComparison.Ordinal));
    }
}
