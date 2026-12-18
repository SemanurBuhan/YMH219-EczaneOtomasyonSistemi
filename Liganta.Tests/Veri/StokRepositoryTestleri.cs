using Liganta.Core.Karekod;
using Liganta.Core.Stok;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;
using Liganta.Data.Repolar;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.Veri;

public class StokRepositoryTestleri : IDisposable
{
    private const string GS = "\u001D";
    private const string Barkod13 = "8699504010015";
    private const string Gtin14 = "08699504010015";
    private static readonly DateTime Simdi = new(2026, 12, 16, 10, 0, 0);
    private static readonly DateOnly Bugun = new(2026, 12, 16);

    private readonly SqliteBaglami _veri = new();

    public void Dispose() => _veri.Dispose();

    private async Task<Ilac> IlacEkleAsync(string barkod = Barkod13, string ad = "Test İlacı", int kritik = 0)
    {
        var ilac = new Ilac(ad, new Barkod(barkod), 50m, 10, kritik, "Etken");
        await using var baglam = _veri.YeniBaglam();
        baglam.Urunler.Add(ilac);
        await baglam.SaveChangesAsync();
        return ilac;
    }

    private async Task<StokPartisi> PartiEkleAsync(Guid urunId, string partiNo, DateOnly skt, int miktar, DateTime? giris = null)
    {
        var parti = new StokPartisi(urunId, partiNo, skt, miktar, 20m, giris ?? new DateTime(2026, 1, 1));
        await using var baglam = _veri.YeniBaglam();
        var repo = new StokRepository(baglam);
        await repo.PartiEkleAsync(parti);
        await repo.KaydetAsync();
        return parti;
    }

    [Fact]
    public async Task F10_Parti_Eklenir_Ve_UrunPartiNoSKT_Ile_Bulunur()
    {
        var ilac = await IlacEkleAsync();
        var parti = await PartiEkleAsync(ilac.Id, "LOT1", new DateOnly(2027, 5, 1), 7);

        await using var baglam = _veri.YeniBaglam();
        var repo = new StokRepository(baglam);
        var bulunan = await repo.PartiBulAsync(ilac.Id, "LOT1", new DateOnly(2027, 5, 1));

        Assert.Equal(parti.Id, bulunan?.Id);
        Assert.Equal(7, bulunan!.Miktar);
        Assert.Equal(new DateOnly(2027, 5, 1), bulunan.SonKullanmaTarihi);
        Assert.Null(await repo.PartiBulAsync(ilac.Id, "LOT1", new DateOnly(2027, 5, 2)));
        Assert.Null(await repo.PartiBulAsync(ilac.Id, "LOT2", new DateOnly(2027, 5, 1)));
        Assert.Null(await repo.PartiBulAsync(Guid.NewGuid(), "LOT1", new DateOnly(2027, 5, 1)));
    }

    [Fact]
    public async Task F10_UrununPartileri_SadeceStoktaOlanlar_Tukenmisleri_Gizler_Ve_SKT_Siralar()
    {
        var ilac = await IlacEkleAsync();
        await PartiEkleAsync(ilac.Id, "GEC", new DateOnly(2028, 1, 1), 3);
        await PartiEkleAsync(ilac.Id, "ERKEN", new DateOnly(2027, 1, 1), 3);
        await PartiEkleAsync(ilac.Id, "BOS", new DateOnly(2027, 6, 1), 0);

        await using var baglam = _veri.YeniBaglam();
        var repo = new StokRepository(baglam);
        var stoktakiler = await repo.UrununPartileriniGetirAsync(ilac.Id, true);
        var hepsi = await repo.UrununPartileriniGetirAsync(ilac.Id, false);

        Assert.Equal(["ERKEN", "GEC"], stoktakiler.Select(p => p.PartiNo).ToArray());
        Assert.Equal(3, hepsi.Count);
    }

    [Fact]
    public async Task F10_MiadiYaklasanPartiler_SKT_Sinir_Dahil_Ve_Miktar_Sifirdan_Buyuk()
    {
        var ilac = await IlacEkleAsync();
        var sinir = Bugun.AddDays(30);
        await PartiEkleAsync(ilac.Id, "SINIR", sinir, 2);
        await PartiEkleAsync(ilac.Id, "DISARI", sinir.AddDays(1), 2);
        await PartiEkleAsync(ilac.Id, "BOS", sinir.AddDays(-1), 0);
        await PartiEkleAsync(ilac.Id, "GECMIS", Bugun.AddDays(-10), 2, new DateTime(2026, 1, 1));

        await using var baglam = _veri.YeniBaglam();
        var liste = await new StokRepository(baglam).MiadiYaklasanPartileriGetirAsync(sinir);

        Assert.Equal(["GECMIS", "SINIR"], liste.Select(p => p.PartiNo).ToArray());
    }

    [Theory]
    [InlineData(Barkod13)]
    [InlineData(Gtin14)]
    public async Task F10_KutuBul_13_Ve_14_Haneli_Gtin_Ile_Ayni_Kutuyu_Bulur(string arama)
    {
        var ilac = await IlacEkleAsync();
        var parti = await PartiEkleAsync(ilac.Id, "LOT1", new DateOnly(2027, 5, 1), 1);
        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new StokRepository(baglam);
            await repo.KutuEkleAsync(new KarekodKutu(new Barkod(Gtin14), "SN1", "LOT1", new DateOnly(2027, 5, 1), parti.Id));
            await repo.KaydetAsync();
        }

        await using var yeni = _veri.YeniBaglam();
        var kutu = await new StokRepository(yeni).KutuBulAsync(new Barkod(arama), "SN1");

        Assert.NotNull(kutu);
        Assert.Equal("SN1", kutu.SeriNo);
        Assert.Equal(parti.Id, kutu.StokPartisiId);
    }

    [Fact]
    public async Task F10_KutuBul_Farkli_SeriNo_Null_Doner()
    {
        var ilac = await IlacEkleAsync();
        var parti = await PartiEkleAsync(ilac.Id, "LOT1", new DateOnly(2027, 5, 1), 1);
        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new StokRepository(baglam);
            await repo.KutuEkleAsync(new KarekodKutu(new Barkod(Gtin14), "SN1", "LOT1", new DateOnly(2027, 5, 1), parti.Id));
            await repo.KaydetAsync();
        }

        await using var yeni = _veri.YeniBaglam();

        Assert.Null(await new StokRepository(yeni).KutuBulAsync(new Barkod(Barkod13), "SN2"));
    }

    [Fact]
    public async Task F10_Ayni_Gtin_Ve_SeriNo_Ile_Ikinci_Kutu_Kaydedilemez()
    {
        var ilac = await IlacEkleAsync();
        var parti = await PartiEkleAsync(ilac.Id, "LOT1", new DateOnly(2027, 5, 1), 2);
        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new StokRepository(baglam);
            await repo.KutuEkleAsync(new KarekodKutu(new Barkod(Gtin14), "SN1", "LOT1", new DateOnly(2027, 5, 1), parti.Id));
            await repo.KaydetAsync();
        }

        await using var yeni = _veri.YeniBaglam();
        var yeniRepo = new StokRepository(yeni);
        await yeniRepo.KutuEkleAsync(new KarekodKutu(new Barkod(Barkod13), "SN1", "LOT1", new DateOnly(2027, 5, 1), parti.Id));

        await Assert.ThrowsAsync<DbUpdateException>(() => yeniRepo.KaydetAsync());
    }

    [Fact]
    public async Task F10_Kutu_Durumu_Guncellenince_Kalici_Olur()
    {
        var ilac = await IlacEkleAsync();
        var parti = await PartiEkleAsync(ilac.Id, "LOT1", new DateOnly(2027, 5, 1), 1);
        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new StokRepository(baglam);
            await repo.KutuEkleAsync(new KarekodKutu(new Barkod(Gtin14), "SN1", "LOT1", new DateOnly(2027, 5, 1), parti.Id));
            await repo.KaydetAsync();
        }
        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new StokRepository(baglam);
            var kutu = await repo.KutuBulAsync(new Barkod(Gtin14), "SN1");
            kutu!.SatisaCik(Simdi);
            await repo.KutuGuncelleAsync(kutu);
            await repo.KaydetAsync();
        }

        await using var yeni = _veri.YeniBaglam();
        var okunan = await new StokRepository(yeni).KutuBulAsync(new Barkod(Gtin14), "SN1");

        Assert.Equal(KarekodKutuDurumu.Satildi, okunan!.Durum);
        Assert.Equal(Simdi, okunan.SonDurumTarihi);
    }

    [Fact]
    public async Task F10_Toplam_Miktarlar_Urun_Bazinda_Toplanir()
    {
        var birinci = await IlacEkleAsync(Barkod13, "Birinci");
        var ikinci = await IlacEkleAsync("8699504010022", "İkinci");
        await PartiEkleAsync(birinci.Id, "A", new DateOnly(2027, 1, 1), 3);
        await PartiEkleAsync(birinci.Id, "B", new DateOnly(2027, 2, 1), 4);
        await PartiEkleAsync(ikinci.Id, "C", new DateOnly(2027, 1, 1), 5);

        await using var baglam = _veri.YeniBaglam();
        var repo = new StokRepository(baglam);
        var toplamlar = await repo.UrunlerinToplamMiktarlariniGetirAsync();

        Assert.Equal(7, await repo.UrununToplamMiktariniGetirAsync(birinci.Id));
        Assert.Equal(5, await repo.UrununToplamMiktariniGetirAsync(ikinci.Id));
        Assert.Equal(0, await repo.UrununToplamMiktariniGetirAsync(Guid.NewGuid()));
        Assert.Equal(7, toplamlar[birinci.Id]);
        Assert.Equal(5, toplamlar[ikinci.Id]);
    }

    [Fact]
    public async Task F10_Hareketler_Tarih_Araligina_Gore_Getirilir()
    {
        var ilac = await IlacEkleAsync();
        var parti = await PartiEkleAsync(ilac.Id, "A", new DateOnly(2027, 1, 1), 10);
        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new StokRepository(baglam);
            await repo.HareketEkleAsync(new StokHareketi(ilac.Id, parti.Id, StokHareketTuru.MalKabul, 10, new DateTime(2026, 12, 1)));
            await repo.HareketEkleAsync(new StokHareketi(ilac.Id, parti.Id, StokHareketTuru.Satis, 2, new DateTime(2026, 12, 10)));
            await repo.KaydetAsync();
        }

        await using var yeni = _veri.YeniBaglam();
        var yeniRepo = new StokRepository(yeni);

        Assert.Equal(2, (await yeniRepo.HareketleriGetirAsync(ilac.Id)).Count);
        var aralik = await yeniRepo.HareketleriGetirAsync(ilac.Id, new DateTime(2026, 12, 5), new DateTime(2026, 12, 20));
        Assert.Equal(2, Assert.Single(aralik).Miktar);
    }

    [Fact]
    public async Task F11_UctanUca_Karekod_Girisi_Ve_Fefo_Dusumu_Ayni_Baglamda_Calisir()
    {
        await using var baglam = _veri.YeniBaglam();
        var urunler = new UrunRepository(baglam);
        var stok = new StokRepository(baglam);
        var ilac = new Ilac("Test İlacı", new Barkod(Barkod13), 50m, 10, 0, "Etken");
        await urunler.EkleAsync(ilac);
        await urunler.KaydetAsync();
        var servis = new StokServisi(urunler, stok, new KarekodCozucu(), new SabitSaat(Simdi));

        string Karekod(string parti, string skt, string seri) => $"01{Gtin14}17{skt}10{parti}{GS}21{seri}";

        var ilk = await servis.KarekodlaGirisYapAsync(Karekod("GEC", "281231", "S1"), 30m);
        await servis.KarekodlaGirisYapAsync(Karekod("GEC", "281231", "S2"), 30m);
        var erken = await servis.KarekodlaGirisYapAsync(Karekod("ERKEN", "270601", "S3"), 30m);
        await servis.KarekodlaGirisYapAsync(Karekod("ERKEN", "270601", "S4"), 30m);

        Assert.True(ilk.YeniPartiOlusturuldu);
        Assert.True(erken.YeniPartiOlusturuldu);
        await Assert.ThrowsAsync<KarekodTekrarHatasi>(() => servis.KarekodlaGirisYapAsync(Karekod("ERKEN", "270601", "S4"), 30m));
        Assert.Equal(4, await stok.UrununToplamMiktariniGetirAsync(ilac.Id));

        var dusumler = await servis.StokDusAsync(ilac.Id, 3, "Satış");

        Assert.Equal(2, dusumler.Count);
        Assert.Equal("ERKEN", dusumler[0].PartiNo);
        Assert.Equal(2, dusumler[0].Adet);
        Assert.Equal("GEC", dusumler[1].PartiNo);
        Assert.Equal(1, dusumler[1].Adet);

        await using var kontrol = _veri.YeniBaglam();
        var kontrolStok = new StokRepository(kontrol);
        Assert.Equal(1, await kontrolStok.UrununToplamMiktariniGetirAsync(ilac.Id));
        var partiler = await kontrolStok.UrununPartileriniGetirAsync(ilac.Id, true);
        var kalan = Assert.Single(partiler);
        Assert.Equal("GEC", kalan.PartiNo);
        var hareketler = await kontrolStok.HareketleriGetirAsync(ilac.Id);
        Assert.Equal(4, hareketler.Count(h => h.Tur == StokHareketTuru.MalKabul));
        Assert.Equal(3, hareketler.Where(h => h.Tur == StokHareketTuru.Satis).Sum(h => h.Miktar));
    }

    [Fact]
    public async Task F11_UctanUca_Yetersiz_Stokta_Veritabani_Degismez()
    {
        await using var baglam = _veri.YeniBaglam();
        var urunler = new UrunRepository(baglam);
        var stok = new StokRepository(baglam);
        var ilac = new Ilac("Test İlacı", new Barkod(Barkod13), 50m, 10, 0, "Etken");
        await urunler.EkleAsync(ilac);
        await urunler.KaydetAsync();
        var servis = new StokServisi(urunler, stok, new KarekodCozucu(), new SabitSaat(Simdi));
        await servis.KarekodlaGirisYapAsync($"01{Gtin14}17281231" + $"10LOT{GS}21S1", 30m);

        await Assert.ThrowsAsync<YetersizStokHatasi>(() => servis.StokDusAsync(ilac.Id, 2));

        await using var kontrol = _veri.YeniBaglam();
        Assert.Equal(1, await new StokRepository(kontrol).UrununToplamMiktariniGetirAsync(ilac.Id));
    }
}
