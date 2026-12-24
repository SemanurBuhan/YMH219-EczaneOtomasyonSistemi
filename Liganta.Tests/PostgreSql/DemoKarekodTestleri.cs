using Liganta.Core.Arayuzler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Urunler;
using Liganta.Data.Repolar;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class DemoKarekodTestleri : IAsyncLifetime
{
    private readonly PostgreSqlVeritabani _vt;
    private readonly KarekodCozucu _cozucu = new();

    public DemoKarekodTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public Task InitializeAsync() => _vt.TemizleAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static DemoKarekodServisi Servis(Liganta.Data.LigantaDbContext baglam) =>
        new(new UrunRepository(baglam), new StokRepository(baglam), HerkeseIzinVerenYetkiDenetleyici.Ornek, TimeProvider.System);

    [Fact]
    public async Task Bos_Eczanede_Kutu_Onerilmez()
    {
        await using var baglam = _vt.YeniBaglam();

        Assert.Null(await Servis(baglam).SatisIcinOnerAsync());
        Assert.Null(await Servis(baglam).MalKabulIcinUretAsync());
    }

    [Fact]
    public async Task Satis_Icin_Stoktaki_Recetesiz_Kutu_Onerilir()
    {
        await _vt.DemoYukleAsync();
        await using var baglam = _vt.YeniBaglam();

        for (var i = 0; i < 5; i++)
        {
            var karekod = await Servis(baglam).SatisIcinOnerAsync();

            Assert.True(_cozucu.TryCoz(karekod!, out var icerik));
            var kutu = await baglam.KarekodKutulari.SingleAsync(k => k.SeriNo == icerik!.SeriNo);
            Assert.True(kutu.StoktaMi);
            var parti = await baglam.StokPartileri.SingleAsync(p => p.Id == kutu.StokPartisiId);
            Assert.False((await baglam.Urunler.OfType<Ilac>().SingleAsync(u => u.Id == parti.UrunId)).ReceteGerekir);
        }
    }

    [Fact]
    public async Task Mal_Kabul_Icin_Her_Seferinde_Yeni_Seri_No_Uretilir()
    {
        await _vt.DemoYukleAsync();
        await using var baglam = _vt.YeniBaglam();
        var seriler = new HashSet<string>();

        for (var i = 0; i < 20; i++)
        {
            var kutu = await Servis(baglam).MalKabulIcinUretAsync();

            Assert.True(_cozucu.TryCoz(kutu!.Karekod, out var icerik));
            Assert.True(kutu.AlisFiyati > 0);
            Assert.True(icerik!.SonKullanmaTarihi > DateOnly.FromDateTime(DateTime.Today));
            Assert.True(seriler.Add(icerik.SeriNo!));
            Assert.False(await baglam.KarekodKutulari.AnyAsync(k => k.SeriNo == icerik.SeriNo));
        }
    }
}
