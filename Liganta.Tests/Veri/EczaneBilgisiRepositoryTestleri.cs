using Liganta.Core.Eczane;
using Liganta.Data.Repolar;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.Veri;

public class EczaneBilgisiRepositoryTestleri : IDisposable
{
    private static readonly DateTime Simdi = new(2026, 12, 18, 9, 0, 0);

    private readonly SqliteBaglami _veri = new();

    public void Dispose() => _veri.Dispose();

    private async Task EkleAsync(EczaneBilgisi bilgi)
    {
        await using var baglam = _veri.YeniBaglam();
        var repo = new EczaneBilgisiRepository(baglam);
        await repo.EkleAsync(bilgi);
        await repo.KaydetAsync();
    }

    [Fact]
    public async Task F37_Kayit_Yokken_Getir_Bos_Doner()
    {
        await using var baglam = _veri.YeniBaglam();

        Assert.Null(await new EczaneBilgisiRepository(baglam).GetirAsync());
    }

    [Fact]
    public async Task F37_Eczane_Kaydedilir_Ve_Tum_Alanlariyla_Okunur()
    {
        var bilgi = new EczaneBilgisi("Çam Eczanesi", "Ankara", "Çankaya", Simdi);
        await EkleAsync(bilgi);

        await using var baglam = _veri.YeniBaglam();
        var okunan = await new EczaneBilgisiRepository(baglam).GetirAsync();

        Assert.NotNull(okunan);
        Assert.Equal(bilgi.Id, okunan.Id);
        Assert.Equal("Çam Eczanesi", okunan.Ad);
        Assert.Equal("Ankara", okunan.Il);
        Assert.Equal("Çankaya", okunan.Ilce);
        Assert.Equal(Simdi, okunan.OlusturmaTarihi);
    }

    [Fact]
    public async Task F37_Guncelleme_Kaydedilir_Ve_Satir_Sayisi_Artmaz()
    {
        await EkleAsync(new EczaneBilgisi("Eski Ad", "İzmir", "Konak", Simdi));

        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new EczaneBilgisiRepository(baglam);
            var okunan = (await repo.GetirAsync())!;
            okunan.Guncelle("Yeni Ad", "Ankara", "Çankaya");
            await repo.GuncelleAsync(okunan);
            await repo.KaydetAsync();
        }

        await using var kontrol = _veri.YeniBaglam();
        var sonra = (await new EczaneBilgisiRepository(kontrol).GetirAsync())!;
        Assert.Equal("Yeni Ad", sonra.Ad);
        Assert.Equal("Çankaya, Ankara", sonra.KonumMetni);
        Assert.Equal(1, await kontrol.EczaneBilgileri.CountAsync());
    }

    [Fact]
    public async Task F37_Izlenmeyen_Nesne_Guncellenebilir()
    {
        var bilgi = new EczaneBilgisi("Eski Ad", "İzmir", "Konak", Simdi);
        await EkleAsync(bilgi);
        bilgi.Guncelle("Başka Ad", "İzmir", "Konak");

        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new EczaneBilgisiRepository(baglam);
            await repo.GuncelleAsync(bilgi);
            await repo.KaydetAsync();
        }

        await using var kontrol = _veri.YeniBaglam();
        Assert.Equal("Başka Ad", (await new EczaneBilgisiRepository(kontrol).GetirAsync())!.Ad);
    }

    [Fact]
    public async Task F37_Birden_Fazla_Satir_Varsa_En_Eskisi_Doner()
    {
        await EkleAsync(new EczaneBilgisi("İkinci", "Ankara", "Çankaya", Simdi.AddDays(1)));
        await EkleAsync(new EczaneBilgisi("Birinci", "Ankara", "Çankaya", Simdi));

        await using var baglam = _veri.YeniBaglam();
        Assert.Equal("Birinci", (await new EczaneBilgisiRepository(baglam).GetirAsync())!.Ad);
    }

    [Fact]
    public async Task F37_Bos_Nesne_Ekleme_Ve_Guncelleme_Reddedilir()
    {
        await using var baglam = _veri.YeniBaglam();
        var repo = new EczaneBilgisiRepository(baglam);

        await Assert.ThrowsAsync<ArgumentNullException>(() => repo.EkleAsync(null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => repo.GuncelleAsync(null!));
    }
}
