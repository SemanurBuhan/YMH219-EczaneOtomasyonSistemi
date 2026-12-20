namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class SutPostgreSqlTestleri : IAsyncLifetime
{
    private readonly PostgreSqlVeritabani _vt;

    public SutPostgreSqlTestleri(PostgreSqlVeritabani vt)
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
    public async Task E01_Demo_Verisi_11_Riskli_Grup_Kuralini_Jsonb_Kosuluyla_Yukler()
    {
        Assert.Equal(11, await _vt.TekDegerAsync<long>("SELECT count(DISTINCT riskli_grup) FROM kural.sut_kurallari WHERE onay_zamani IS NOT NULL"));
        Assert.Equal("LDL", await _vt.TekDegerAsync<string>("SELECT kosul->>'test' FROM kural.sut_kurallari WHERE kod = 'STATIN-LDL'"));
    }

    [Fact]
    public async Task E02_Ayni_Kod_Ve_Baslangic_Ikinci_Kez_Eklenemez()
    {
        var hata = await Record.ExceptionAsync(() => _vt.KomutAsync(
            "INSERT INTO kural.sut_kurallari (id, kod, riskli_grup, aciklama, tip, kapsam_tipi, kapsam_degeri, kosul, sonuc, gecerlilik_baslangic, kaynak) " +
            "SELECT gen_random_uuid(), kod, riskli_grup, aciklama, tip, kapsam_tipi, kapsam_degeri, kosul, sonuc, gecerlilik_baslangic, kaynak FROM kural.sut_kurallari LIMIT 1"));

        Assert.NotNull(hata);
        Assert.Contains("ix_sut_kurallari_kod_gecerlilik_baslangic", hata.Message);
    }
}
