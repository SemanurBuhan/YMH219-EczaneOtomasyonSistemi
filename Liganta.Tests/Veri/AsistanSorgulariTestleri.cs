using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Data.Repolar;

namespace Liganta.Tests.Veri;

public class AsistanSorgulariTestleri : IDisposable
{
    private readonly SqliteBaglami _veri = new();

    public void Dispose() => _veri.Dispose();

    private async Task UrunEkleAsync(string ad, string barkod, int kritik, params (DateOnly Skt, int Miktar)[] partiler)
    {
        var ilac = new Ilac(ad, new Barkod(barkod), 50m, 10, kritik, "Etken");
        await using var baglam = _veri.YeniBaglam();
        baglam.Urunler.Add(ilac);
        var sira = 0;
        foreach (var (skt, miktar) in partiler)
        {
            baglam.StokPartileri.Add(new StokPartisi(ilac.Id, $"P{++sira}", skt, miktar, 20m, new DateTime(2026, 1, 1)));
        }
        await baglam.SaveChangesAsync();
    }

    [Fact]
    public async Task Urun_Stogu_Partilerin_Toplamidir_Ve_Turkce_Harfe_Bakmaz()
    {
        await UrunEkleAsync("İbuprofen 400 mg", "8699504010015", 5, (new DateOnly(2027, 5, 1), 12), (new DateOnly(2028, 1, 1), 8));

        await using var baglam = _veri.YeniBaglam();
        var sonuc = await new AsistanSorgulari(baglam).UrunStokAraAsync("ibuprofen 400", 5);

        var satir = Assert.Single(sonuc);
        Assert.Equal("İbuprofen 400 mg", satir.Ad);
        Assert.Equal(20, satir.Kutu);
    }

    [Fact]
    public async Task Bulunmayan_Urun_Bos_Liste_Doner()
    {
        await UrunEkleAsync("Parol 500 mg", "8699504010015", 5, (new DateOnly(2027, 5, 1), 3));

        await using var baglam = _veri.YeniBaglam();
        var sonuc = await new AsistanSorgulari(baglam).UrunStokAraAsync("olmayanilac", 5);

        Assert.Empty(sonuc);
    }

    [Fact]
    public async Task Kritik_Stok_Ve_Miad_Sorgulari_Kayitlardan_Gelir()
    {
        await UrunEkleAsync("Az Kalan", "8699504010015", 10, (new DateOnly(2027, 1, 15), 2));
        await UrunEkleAsync("Bol Olan", "8699504010022", 10, (new DateOnly(2029, 1, 1), 50));

        await using var baglam = _veri.YeniBaglam();
        var sorgular = new AsistanSorgulari(baglam);
        var kritik = await sorgular.KritikStokAsync();
        var miad = await sorgular.MiadiYaklasanAsync(new DateOnly(2027, 2, 1));

        Assert.Equal("Az Kalan", Assert.Single(kritik).Ad);
        Assert.Equal("Az Kalan", Assert.Single(miad).Ad);
    }
}
