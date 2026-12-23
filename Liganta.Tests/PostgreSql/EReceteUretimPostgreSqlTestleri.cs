using Liganta.Core.DisSistemler;
using Liganta.Core.DisSistemler.EReceteUretimi;
using Liganta.Core.Hastalar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Data;
using Liganta.Data.Demo;
using Liganta.Data.Repolar;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class EReceteUretimPostgreSqlTestleri : IAsyncLifetime
{
    private static readonly TcKoruyucu Koruyucu = new(Enumerable.Range(1, TcKoruyucu.AnahtarUzunlugu).Select(i => (byte)i).ToArray());

    private readonly PostgreSqlVeritabani _vt;

    public EReceteUretimPostgreSqlTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await _vt.DemoYukleAsync(boyut: DemoVeriBoyutu.Tam);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Demo_Veritabaninda_Uretilen_Her_Ilacin_Stokta_Karekodlu_Kutusu_Var()
    {
        var bugun = DateOnly.FromDateTime(DateTime.UtcNow);
        var kaynak = new EReceteUretimKaynagi(new Fabrika(_vt), Koruyucu);
        var uretici = new EReceteUretici(kaynak);
        HashSet<string> stoktakiAdlar;
        await using (var baglam = _vt.YeniBaglam())
        {
            var urunIdleri = await baglam.KarekodKutulari
                .Where(k => k.Durum == KarekodKutuDurumu.Stokta && k.SonKullanmaTarihi >= bugun)
                .Join(baglam.StokPartileri, k => k.StokPartisiId, p => p.Id, (k, p) => p.UrunId)
                .Distinct()
                .ToListAsync();
            stoktakiAdlar = (await baglam.Urunler.OfType<Ilac>().Where(i => urunIdleri.Contains(i.Id)).Select(i => i.Ad).ToListAsync()).ToHashSet();
        }
        var hastalar = await kaynak.HastalarAsync();

        var adlar = new HashSet<string>();
        foreach (var no in new[] { "7QK3M2X", "A1B2C3D", "ZZ9Y8X7", "4TR5P2K", "M3N4P5R", "9KL2V7Y", "B8C7D6E", "1AA2BB3", "XY12Z34", "P0R9S8T" })
        {
            var uretilen = await uretici.UretAsync(no, bugun);

            Assert.NotNull(uretilen);
            Assert.All(uretilen.Tumu.SelectMany(b => b.Ilaclar), i => Assert.Contains(i.IlacAdi, stoktakiAdlar));
            adlar.Add(uretilen.Ana.HastaAdSoyad);
        }
        Assert.NotEmpty(hastalar);
        Assert.Contains(adlar, a => hastalar.Any(h => h.AdSoyad == a));
    }

    [Fact]
    public async Task Stok_Bitince_Ilac_Uretimde_Kullanilmaz()
    {
        var bugun = DateOnly.FromDateTime(DateTime.UtcNow);
        await _vt.KomutAsync($"UPDATE {StokSemasi()}.karekod_kutulari SET durum = 'Satildi'");
        var kaynak = new EReceteUretimKaynagi(new Fabrika(_vt), Koruyucu);

        Assert.Empty(await kaynak.StoktakiIlaclarAsync(bugun));
        Assert.Null(await new EReceteUretici(kaynak).UretAsync("7QK3M2X", bugun));
    }

    private static string StokSemasi() => "stok";

    private sealed class Fabrika(PostgreSqlVeritabani vt) : IDbContextFactory<LigantaDbContext>
    {
        public LigantaDbContext CreateDbContext() => vt.YeniBaglam();
    }
}
