using Liganta.Core.Hastalar;
using Liganta.Core.Kalicilik;
using Liganta.Data.Repolar;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class HastaPostgreSqlTestleri : IAsyncLifetime
{
    private static readonly TcKoruyucu Koruyucu = new(Enumerable.Range(1, TcKoruyucu.AnahtarUzunlugu).Select(i => (byte)i).ToArray());
    private readonly PostgreSqlVeritabani _vt;

    public HastaPostgreSqlTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public Task InitializeAsync() => _vt.TemizleAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static Hasta Yeni(string ad, string tc) => new(ad, TcKimlikNo.Olustur(tc), null, null, DateTime.UtcNow);

    [Fact]
    public async Task Veritabaninda_Tc_Duz_Metin_Olarak_Saklanmaz_Ama_Tc_Ile_Bulunur()
    {
        await using (var baglam = _vt.YeniBaglam())
        {
            var repo = new HastaRepository(baglam, Koruyucu);
            await repo.EkleAsync(Yeni("Ayşe Yılmaz", "10000000146"));
            await repo.KaydetAsync();
        }

        var saklanan = await _vt.TekDegerAsync<string>("SELECT tc_sifreli FROM cari.hastalar");
        Assert.NotNull(saklanan);
        Assert.DoesNotContain("10000000146", saklanan);
        await using var okuma = _vt.YeniBaglam();
        var bulunan = await new HastaRepository(okuma, Koruyucu).TcIleBulAsync(TcKimlikNo.Olustur("10000000146"));
        Assert.Equal("10000000146", bulunan?.TcKimlikNo?.Deger);
    }

    [Fact]
    public async Task Ayni_Tc_Ikinci_Kez_Kaydedilemez()
    {
        await using (var baglam = _vt.YeniBaglam())
        {
            var repo = new HastaRepository(baglam, Koruyucu);
            await repo.EkleAsync(Yeni("Ayşe Yılmaz", "10000000146"));
            await repo.KaydetAsync();
        }

        await using var ikinci = _vt.YeniBaglam();
        var ikinciRepo = new HastaRepository(ikinci, Koruyucu);
        await ikinciRepo.EkleAsync(Yeni("Fatma Şahin", "10000000146"));

        await Assert.ThrowsAsync<BenzersizlikHatasi>(() => ikinciRepo.KaydetAsync());
    }
}
