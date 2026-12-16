using Liganta.Core.Urunler;
using Liganta.Data.Repolar;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.Veri;

public class UrunRepositoryTestleri : IDisposable
{
    private const string Barkod13 = "8699504010015";
    private const string Gtin14 = "08699504010015";

    private readonly SqliteBaglami _veri = new();

    public void Dispose() => _veri.Dispose();

    private static string BarkodUret(string onEk12) => onEk12 + Barkod.KontrolHanesiHesapla(onEk12);

    private static Ilac IlacOlustur(string ad = "Parasetamol 500 mg", string barkod = Barkod13)
        => new(ad, new Barkod(barkod), 45.5m, 10, 5, "Parasetamol", ReceteTuru.Kirmizi, "N02BE01", true);

    private static IlacDisiUrun IlacDisiOlustur(string ad = "Nemlendirici Krem", string barkod = "8699504010022")
        => new(ad, new Barkod(barkod), 120m, 20, 3, UrunKategorisi.Dermokozmetik, "Marka");

    private async Task EkleKaydetAsync(params Urun[] urunler)
    {
        await using var baglam = _veri.YeniBaglam();
        var repo = new UrunRepository(baglam);
        foreach (var urun in urunler)
        {
            await repo.EkleAsync(urun);
        }
        await repo.KaydetAsync();
    }

    [Fact]
    public async Task F10_Ilac_Kaydedilip_Yeni_Baglamda_Okunur_Turu_Dogru_Gelir()
    {
        var ilac = IlacOlustur();
        await EkleKaydetAsync(ilac);

        await using var baglam = _veri.YeniBaglam();
        var okunan = await new UrunRepository(baglam).GetirAsync(ilac.Id);

        var okunanIlac = Assert.IsType<Ilac>(okunan);
        Assert.Equal(new Barkod(Barkod13), okunanIlac.Barkod);
        Assert.Equal("Parasetamol 500 mg", okunanIlac.Ad);
        Assert.Equal(45.5m, okunanIlac.SatisFiyati);
        Assert.Equal(ReceteTuru.Kirmizi, okunanIlac.ReceteTuru);
        Assert.Equal("N02BE01", okunanIlac.AtcKodu);
        Assert.True(okunanIlac.KarekodTakibiGerekir);
    }

    [Fact]
    public async Task F10_IlacDisiUrun_Kaydedilip_Yeni_Baglamda_Okunur_Turu_Dogru_Gelir()
    {
        var urun = IlacDisiOlustur();
        await EkleKaydetAsync(urun);

        await using var baglam = _veri.YeniBaglam();
        var okunan = await new UrunRepository(baglam).GetirAsync(urun.Id);

        var disi = Assert.IsType<IlacDisiUrun>(okunan);
        Assert.Equal(UrunKategorisi.Dermokozmetik, disi.Kategori);
        Assert.Equal("Marka", disi.Marka);
        Assert.Equal(new Barkod("8699504010022"), disi.Barkod);
        Assert.False(disi.KarekodTakibiGerekir);
    }

    [Fact]
    public async Task F10_Ayni_Barkodlu_Ikinci_Urun_Kaydedilemez()
    {
        await EkleKaydetAsync(IlacOlustur());

        await Assert.ThrowsAsync<DbUpdateException>(() => EkleKaydetAsync(IlacDisiOlustur("Baska", Barkod13)));
    }

    [Fact]
    public async Task F10_Bilinmeyen_Id_Null_Doner()
    {
        await using var baglam = _veri.YeniBaglam();

        Assert.Null(await new UrunRepository(baglam).GetirAsync(Guid.NewGuid()));
    }

    [Theory]
    [InlineData(Barkod13)]
    [InlineData(Gtin14)]
    public async Task F10_BarkodlaBul_13_Ve_14_Haneyle_13_Haneli_Kaydi_Bulur(string arama)
    {
        var ilac = IlacOlustur(barkod: Barkod13);
        await EkleKaydetAsync(ilac);

        await using var baglam = _veri.YeniBaglam();
        var bulunan = await new UrunRepository(baglam).BarkodlaBulAsync(new Barkod(arama));

        Assert.Equal(ilac.Id, bulunan?.Id);
    }

    [Theory]
    [InlineData(Barkod13)]
    [InlineData(Gtin14)]
    public async Task F10_BarkodlaBul_14_Haneli_Kaydi_Her_Iki_Bicimle_Bulur(string arama)
    {
        var ilac = IlacOlustur(barkod: Gtin14);
        await EkleKaydetAsync(ilac);

        await using var baglam = _veri.YeniBaglam();
        var bulunan = await new UrunRepository(baglam).BarkodlaBulAsync(new Barkod(arama));

        Assert.Equal(ilac.Id, bulunan?.Id);
    }

    [Fact]
    public async Task F10_BarkodlaBul_Kayitsiz_Barkodda_Null_Doner()
    {
        await EkleKaydetAsync(IlacOlustur());

        await using var baglam = _veri.YeniBaglam();
        var bulunan = await new UrunRepository(baglam).BarkodlaBulAsync(new Barkod(BarkodUret("869950401003")));

        Assert.Null(bulunan);
    }

    [Fact]
    public async Task F10_AdaGoreAra_Buyuk_Kucuk_Harf_Duyarsizdir()
    {
        await EkleKaydetAsync(IlacOlustur("Parasetamol 500 mg"), IlacDisiOlustur("Krem"));

        await using var baglam = _veri.YeniBaglam();
        var repo = new UrunRepository(baglam);

        Assert.Single(await repo.AdaGoreAraAsync("PARASET"));
        Assert.Single(await repo.AdaGoreAraAsync("parasetamol"));
        Assert.Single(await repo.AdaGoreAraAsync("  kRem  "));
    }

    [Fact]
    public async Task F10_AdaGoreAra_EnFazla_Sinirini_Uygular()
    {
        var urunler = Enumerable.Range(1, 5)
            .Select(i => IlacDisiOlustur($"Krem {i}", BarkodUret($"86995040{i:D4}")))
            .ToArray();
        await EkleKaydetAsync(urunler);

        await using var baglam = _veri.YeniBaglam();
        var sonuc = await new UrunRepository(baglam).AdaGoreAraAsync("krem", 3);

        Assert.Equal(3, sonuc.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task F10_AdaGoreAra_Bos_Metinde_Bos_Liste_Doner(string metin)
    {
        await EkleKaydetAsync(IlacOlustur());

        await using var baglam = _veri.YeniBaglam();

        Assert.Empty(await new UrunRepository(baglam).AdaGoreAraAsync(metin));
    }

    [Fact]
    public async Task F10_AdaGoreAra_EnFazla_Sifirsa_Bos_Liste_Doner()
    {
        await EkleKaydetAsync(IlacOlustur());

        await using var baglam = _veri.YeniBaglam();

        Assert.Empty(await new UrunRepository(baglam).AdaGoreAraAsync("para", 0));
    }

    [Fact]
    public async Task F10_Listele_SadeceAktifler_Pasif_Urunu_Gizler()
    {
        var aktif = IlacOlustur();
        var pasif = IlacDisiOlustur();
        pasif.Pasiflestir();
        await EkleKaydetAsync(aktif, pasif);

        await using var baglam = _veri.YeniBaglam();
        var repo = new UrunRepository(baglam);

        Assert.Single(await repo.ListeleAsync(true));
        Assert.Equal(2, (await repo.ListeleAsync(false)).Count);
    }

    [Fact]
    public async Task F10_Guncelle_Fiyat_Degisikligini_Kalici_Yapar()
    {
        var ilac = IlacOlustur();
        await EkleKaydetAsync(ilac);

        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new UrunRepository(baglam);
            var urun = await repo.GetirAsync(ilac.Id);
            urun!.FiyatGuncelle(99.9m);
            await repo.GuncelleAsync(urun);
            await repo.KaydetAsync();
        }

        await using var yeni = _veri.YeniBaglam();
        Assert.Equal(99.9m, (await new UrunRepository(yeni).GetirAsync(ilac.Id))!.SatisFiyati);
    }
}
