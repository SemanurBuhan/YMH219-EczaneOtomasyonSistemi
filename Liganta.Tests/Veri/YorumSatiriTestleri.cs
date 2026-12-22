using System.Text.RegularExpressions;

namespace Liganta.Tests.Veri;

public sealed class YorumSatiriTestleri
{
    private static readonly Regex YorumSatiri = new(@"^\uFEFF?\s*(//|/\*)", RegexOptions.Compiled);

    [Fact]
    public void Kodda_Ve_Migration_Dosyalarinda_Yorum_Satiri_Yok()
    {
        var kok = new DirectoryInfo(AppContext.BaseDirectory);
        while (kok is not null && !File.Exists(Path.Combine(kok.FullName, "Liganta.sln")))
        {
            kok = kok.Parent;
        }
        Assert.NotNull(kok);

        var ayrac = Path.DirectorySeparatorChar;
        var ihlaller = new[] { "Liganta.Core", "Liganta.Data", "Liganta.UI", "Liganta.Tests" }
            .SelectMany(p => Directory.EnumerateFiles(Path.Combine(kok.FullName, p), "*.cs", SearchOption.AllDirectories))
            .Where(d => !d.Contains($"{ayrac}obj{ayrac}") && !d.Contains($"{ayrac}bin{ayrac}"))
            .SelectMany(d => File.ReadLines(d).Select((satir, i) => (Dosya: Path.GetFileName(d), No: i + 1, Satir: satir)))
            .Where(s => YorumSatiri.IsMatch(s.Satir))
            .Select(s => $"{s.Dosya}:{s.No}: {s.Satir.Trim()}")
            .ToList();

        Assert.True(ihlaller.Count == 0, "Yorum satırı kalmamalı:\n" + string.Join("\n", ihlaller));
    }
}
