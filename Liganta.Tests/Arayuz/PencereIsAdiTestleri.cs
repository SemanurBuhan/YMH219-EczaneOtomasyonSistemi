using System.Text.RegularExpressions;

namespace Liganta.Tests.Arayuz;

public sealed partial class PencereIsAdiTestleri
{
    [GeneratedRegex("""\},\s*"([a-z-]+)"\)|=>\s*[^;]*,\s*"([a-z-]+)"\)""")]
    private static partial Regex IsAdi();

    private static string EkranKlasoru()
    {
        var kok = new DirectoryInfo(AppContext.BaseDirectory);
        while (kok is not null && !File.Exists(Path.Combine(kok.FullName, "Liganta.sln")))
        {
            kok = kok.Parent;
        }
        Assert.NotNull(kok);
        return Path.Combine(kok.FullName, "Liganta.UI", "Ekranlar");
    }

    [Fact]
    public void Pencerenin_Is_Adi_Onu_Acan_Ekranin_Is_Adiyla_Ayni_Olamaz()
    {
        var dosyalar = Directory.EnumerateFiles(EkranKlasoru(), "*.cs", SearchOption.AllDirectories)
            .Select(d => (Ad: Path.GetFileName(d), Kod: File.ReadAllText(d)))
            .ToList();
        var pencereler = dosyalar.Where(d => d.Kod.Contains(": IslemliPencere", StringComparison.Ordinal)).ToList();
        var digerleri = dosyalar.Except(pencereler).ToList();

        var cakisanlar = pencereler
            .SelectMany(p => IsAdi().Matches(p.Kod).Select(m => (p.Ad, Is: m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value)))
            .Distinct()
            .Where(p => digerleri.Any(d => d.Kod.Contains($"\"{p.Is}\"", StringComparison.Ordinal)))
            .Select(p => $"{p.Ad}: {p.Is}")
            .ToList();

        Assert.NotEmpty(pencereler);
        Assert.True(cakisanlar.Count == 0, string.Join(Environment.NewLine, cakisanlar));
    }
}
