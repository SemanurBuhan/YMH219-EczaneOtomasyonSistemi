using Liganta.Core.Sut;
using Liganta.Data.Repolar;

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
    [Fact]
    public async Task E02_Depo_Yalnizca_Recete_Tarihinde_Gecerli_Ve_Onayli_Kurallari_Getirir()
    {
        await using (var baglam = _vt.YeniBaglam())
        {
            var eski = new SutKurali("DENEME-DOZ", null, "Eski sürüm", SutKuralTipi.Doz, SutKapsamTipi.EtkenMadde, "deneme", """{"gunlukEnFazlaMg":100}""", SutKuralSonucu.Uyari, new DateOnly(2026, 1, 1), RiskliGrupKurallari.OrnekKaynak);
            eski.OnayiSistemdenVer(DateTime.UtcNow);
            eski.Sonlandir(new DateOnly(2026, 6, 30));
            var yeni = new SutKurali("DENEME-DOZ", null, "Yeni sürüm", SutKuralTipi.Doz, SutKapsamTipi.EtkenMadde, "deneme", """{"gunlukEnFazlaMg":50}""", SutKuralSonucu.Uyari, new DateOnly(2026, 7, 1), RiskliGrupKurallari.OrnekKaynak);
            yeni.OnayiSistemdenVer(DateTime.UtcNow);
            var onaysiz = new SutKurali("DENEME-ONAYSIZ", null, "Onay bekliyor", SutKuralTipi.Doz, SutKapsamTipi.EtkenMadde, "deneme", """{"gunlukEnFazlaMg":10}""", SutKuralSonucu.Uyari, new DateOnly(2026, 1, 1), RiskliGrupKurallari.OrnekKaynak);
            baglam.SutKurallari.AddRange(eski, yeni, onaysiz);
            await baglam.SaveChangesAsync();
        }

        await using var okuma = _vt.YeniBaglam();
        var depo = new SutKuralRepository(okuma);
        var mayis = await depo.TarihteGecerliKurallariGetirAsync(new DateOnly(2026, 5, 10));
        var aralik = await depo.TarihteGecerliKurallariGetirAsync(new DateOnly(2026, 12, 22));

        Assert.Equal("Eski sürüm", Assert.Single(mayis, k => k.Kod == "DENEME-DOZ").Aciklama);
        Assert.Equal("Yeni sürüm", Assert.Single(aralik, k => k.Kod == "DENEME-DOZ").Aciklama);
        Assert.DoesNotContain(aralik, k => k.Kod == "DENEME-ONAYSIZ");
        Assert.Contains(aralik, k => k.Kod == "STATIN-LDL");
    }
}
