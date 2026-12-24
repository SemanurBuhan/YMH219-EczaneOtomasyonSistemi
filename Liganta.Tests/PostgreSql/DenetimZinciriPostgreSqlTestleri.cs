using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Core.Zaman;
using Liganta.Data.Demo;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class DenetimZinciriPostgreSqlTestleri : IAsyncLifetime
{
    private static readonly DateTime Simdi = new DateTime(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc).AddTicks(1234567);

    private readonly PostgreSqlVeritabani _vt;

    public DenetimZinciriPostgreSqlTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public Task InitializeAsync() => _vt.TemizleAsync();

    public Task DisposeAsync() => _vt.TemizleAsync();

    private static DenetimKaydi Kayit(string aciklama) => new(Simdi, DenetimIslemi.Cikis, null, "ayse", aciklama);

    private async Task EkleAsync(params string[] aciklamalar)
    {
        await using var baglam = _vt.YeniBaglam();
        foreach (var aciklama in aciklamalar)
        {
            baglam.DenetimKayitlari.Add(Kayit(aciklama));
            await baglam.SaveChangesAsync();
        }
    }

    private async Task<ZincirSonucu> DogrulaAsync()
    {
        await using var baglam = _vt.YeniBaglam();
        return new ZincirDogrulayici(new Sha256OzetHesaplayici()).Dogrula(await new DenetimZinciriRepository(baglam).SiraylaGetirAsync(), []);
    }

    private Task TriggersizCalistirAsync(string sql) => _vt.KomutAsync($"""
        ALTER TABLE kimlik.denetim_kayitlari DISABLE TRIGGER denetim_kaydi_degistirilemez;
        {sql};
        ALTER TABLE kimlik.denetim_kayitlari ENABLE TRIGGER denetim_kaydi_degistirilemez;
        """);

    [Fact]
    public async Task Veritabanindan_Okunan_Zincir_Saglam()
    {
        await EkleAsync("bir", "iki; şğüöçı", "üç");

        var sonuc = await DogrulaAsync();

        Assert.True(sonuc.SaglamMi, sonuc.Mesaj);
        Assert.Equal(3, sonuc.KayitSayisi);
    }

    [Theory]
    [InlineData("UPDATE kimlik.denetim_kayitlari SET aciklama = 'x' WHERE sira = 1")]
    [InlineData("DELETE FROM kimlik.denetim_kayitlari WHERE sira = 1")]
    public async Task Degistirme_Ve_Silme_Reddedilir(string sql)
    {
        await EkleAsync("bir", "iki");

        var hata = await Assert.ThrowsAsync<PostgresException>(() => _vt.KomutAsync(sql));

        Assert.Contains("değiştirilemez", hata.MessageText);
        Assert.True((await DogrulaAsync()).SaglamMi);
    }

    [Fact]
    public async Task Trigger_Atlanarak_Degistirilen_Satir_Bulunur()
    {
        await EkleAsync("bir", "iki", "üç");
        await TriggersizCalistirAsync("UPDATE kimlik.denetim_kayitlari SET aciklama = 'x' WHERE sira = 2");

        var sonuc = await DogrulaAsync();

        Assert.False(sonuc.SaglamMi);
        Assert.Contains("2. kayıt sonradan değiştirilmiş", sonuc.Mesaj);
    }

    [Fact]
    public async Task Trigger_Atlanarak_Silinen_Satir_Bulunur()
    {
        await EkleAsync("bir", "iki", "üç");
        await TriggersizCalistirAsync("DELETE FROM kimlik.denetim_kayitlari WHERE sira = 2");

        Assert.Contains("1 kayıt silinmiş", (await DogrulaAsync()).Mesaj);
    }

    [Fact]
    public async Task Ayni_Anda_Eklenen_Kayitlar_Tek_Zincir_Olur()
    {
        await Task.WhenAll(Enumerable.Range(1, 8).Select(n => Task.Run(() => EkleAsync([.. Enumerable.Range(1, 10).Select(i => $"{n}-{i}")]))));

        var sonuc = await DogrulaAsync();

        Assert.True(sonuc.SaglamMi, sonuc.Mesaj);
        Assert.Equal(80, sonuc.KayitSayisi);
    }

    [Fact]
    public async Task Geri_Alinan_Islemin_Kaydi_Zincire_Girmez()
    {
        await EkleAsync("bir");
        await using (var baglam = _vt.YeniBaglam())
        {
            await using (var islem = await baglam.Database.BeginTransactionAsync())
            {
                baglam.DenetimKayitlari.Add(Kayit("geri alınan"));
                await baglam.SaveChangesAsync();
                await islem.RollbackAsync();
            }
            await using (var islem = await baglam.Database.BeginTransactionAsync())
            {
                baglam.DenetimKayitlari.Add(Kayit("iki"));
                baglam.DenetimKayitlari.Add(Kayit("üç"));
                await baglam.SaveChangesAsync();
                await islem.CommitAsync();
            }
        }

        Assert.Equal(["1|bir", "2|iki", "3|üç"], await _vt.SatirlarAsync("SELECT sira, aciklama FROM kimlik.denetim_kayitlari ORDER BY sira"));
        Assert.True((await DogrulaAsync()).SaglamMi);
    }

    [Fact]
    public async Task Kurcalama_Demo_Verisinde_Bulunur_Gercek_Eczanede_Reddedilir()
    {
        await EkleAsync("bir", "iki");
        await using (var baglam = _vt.YeniBaglam())
        {
            var hata = await Assert.ThrowsAsync<InvalidOperationException>(() => new DenetimKurcalayici(baglam, HerkeseIzinVerenYetkiDenetleyici.Ornek).KurcalaAsync());
            Assert.Equal(DenetimKurcalayici.YalnizcaDemoMesaji, hata.Message);
        }
        Assert.True((await DogrulaAsync()).SaglamMi);

        await using (var baglam = _vt.YeniBaglam())
        {
            await new DemoVeriYukleyici().SifirlaAsync(baglam, TurkiyeSaati.SimdiUtc(TimeProvider.System), "eczaci");
        }
        Assert.True((await DogrulaAsync()).SaglamMi);
        await using (var baglam = _vt.YeniBaglam())
        {
            await new DenetimKurcalayici(baglam, HerkeseIzinVerenYetkiDenetleyici.Ornek).KurcalaAsync();
        }

        Assert.False((await DogrulaAsync()).SaglamMi);
        await Assert.ThrowsAsync<PostgresException>(() => _vt.KomutAsync("DELETE FROM kimlik.denetim_kayitlari"));
    }
}
