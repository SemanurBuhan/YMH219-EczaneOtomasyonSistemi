using System.IO.Compression;
using Liganta.Core.Hastalar;
using Liganta.Data.DisaAktarma;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class TumVeriYaziciPostgreSqlTestleri : IAsyncLifetime
{
    private readonly PostgreSqlVeritabani _vt;

    public TumVeriYaziciPostgreSqlTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await _vt.DemoYukleAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task E16_Zip_Her_Tabloyu_Icerir_Ve_Parola_Ozeti_Koymaz()
    {
        await using var baglam = _vt.YeniBaglam();
        using var akis = new MemoryStream();

        var ozet = await new TumVeriYazici(baglam, new AnahtarsizTcKoruyucu()).ZipYazAsync(akis);

        akis.Position = 0;
        using var zip = new ZipArchive(akis, ZipArchiveMode.Read);
        Assert.Equal(ozet.TabloSayisi + 1, zip.Entries.Count);
        Assert.NotNull(zip.GetEntry("OKUBENI.txt"));
        var kullanicilar = zip.GetEntry("kimlik/kullanicilar.csv");
        Assert.NotNull(kullanicilar);
        using var okuyucu = new StreamReader(kullanicilar.Open());
        var icerik = await okuyucu.ReadToEndAsync();
        Assert.Contains("kullanici_adi", icerik);
        Assert.DoesNotContain("parola_ozeti", icerik);
        Assert.True(ozet.SatirSayisi > 0);
    }
}
