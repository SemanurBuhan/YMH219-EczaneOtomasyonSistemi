using System.Globalization;
using System.Text.RegularExpressions;

namespace Liganta.Tests.Arayuz;

public sealed partial class OkunaklilikTestleri
{
    private const double EnAzPunto = 10;
    private const double EnAzKarsitlik = 7;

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

    private static IEnumerable<string> KodDosyalari() =>
        Directory.EnumerateFiles(ArayuzKlasoru(), "*.cs", SearchOption.AllDirectories)
            .Where(d => !d.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(p => p is "obj" or "bin"));

    [GeneratedRegex(@"new\s+(?:System\.Drawing\.)?Font\([^;]*?,\s*(\d+(?:\.\d+)?)[fF]\b")]
    private static partial Regex YaziTanimi();

    [GeneratedRegex(@"\.Size(?:InPoints)?\s*(?:\*\s*0\.|-\s*\d)")]
    private static partial Regex KucultulenYazi();

    [Fact]
    public void Hicbir_Yazi_On_Puntodan_Kucuk_Tanimlanmaz()
    {
        var kucukler = KodDosyalari()
            .SelectMany(d => YaziTanimi().Matches(File.ReadAllText(d))
                .Where(m => double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) < EnAzPunto)
                .Select(m => $"{Path.GetFileName(d)}: {m.Value}"))
            .ToList();

        Assert.True(kucukler.Count == 0, string.Join(Environment.NewLine, kucukler));
    }

    [Fact]
    public void Yazi_Kucultme_Yalnizca_En_Az_Sinirini_Koruyan_Yerden_Yapilir()
    {
        var kucultenler = KodDosyalari()
            .Where(d => Path.GetFileName(d) != "YaziBoyutu.cs")
            .Where(d => File.ReadLines(d).Any(s => s.Contains("Font", StringComparison.Ordinal) && KucultulenYazi().IsMatch(s)))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(kucultenler.Count == 0, string.Join(Environment.NewLine, kucultenler));
    }

    [Theory]
    [InlineData("#3E4C46", "#FFFFFF")]
    [InlineData("#C3CCC9", "#262C2B")]
    public void Ikincil_Yazi_Zeminde_Rahat_Okunur(string yazi, string zemin)
    {
        var palet = File.ReadAllText(Path.Combine(ArayuzKlasoru(), "Tema", "TemaPaleti.cs"));

        Assert.Contains(yazi, palet);
        Assert.True(Karsitlik(yazi, zemin) >= EnAzKarsitlik);
    }

    private static double Karsitlik(string birinci, string ikinci)
    {
        var a = Parlaklik(birinci);
        var b = Parlaklik(ikinci);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Parlaklik(string renk)
    {
        double Kanal(int baslangic)
        {
            var deger = int.Parse(renk.AsSpan(baslangic, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255d;
            return deger <= 0.03928 ? deger / 12.92 : Math.Pow((deger + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Kanal(1) + 0.7152 * Kanal(3) + 0.0722 * Kanal(5);
    }
}
