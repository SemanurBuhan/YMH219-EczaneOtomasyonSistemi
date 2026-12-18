using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Data.Repolar;
using Liganta.Tests.Sahteler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.Veri;

public class KullaniciYonetimRepositoryTestleri : IDisposable
{
    private static readonly DateTime Simdi = new(2026, 12, 18, 10, 0, 0);

    private readonly SqliteBaglami _veri = new();

    public void Dispose() => _veri.Dispose();

    private async Task<Kullanici> KullaniciEkleAsync(string ad = "ayse.yilmaz")
    {
        var kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, ad);
        await using var baglam = _veri.YeniBaglam();
        var repo = new KullaniciRepository(baglam);
        await repo.EkleAsync(kullanici);
        await repo.KaydetAsync();
        return kullanici;
    }

    private async Task DenetimEkleAsync(DenetimIslemi islem, Guid? kullaniciId)
    {
        await using var baglam = _veri.YeniBaglam();
        var repo = new DenetimKaydiRepository(baglam);
        await repo.EkleAsync(new DenetimKaydi(Simdi, islem, kullaniciId, kullaniciId is null ? null : "ayse.yilmaz"));
        await repo.KaydetAsync();
    }

    private async Task<bool> IslemVarMiAsync(Guid kullaniciId)
    {
        await using var baglam = _veri.YeniBaglam();
        return await new KullaniciRepository(baglam).IslemKaydiVarMiAsync(kullaniciId);
    }

    [Fact]
    public async Task F36_Hic_Kaydi_Olmayan_Kullanicinin_Islem_Kaydi_Yoktur()
    {
        var kullanici = await KullaniciEkleAsync();

        Assert.False(await IslemVarMiAsync(kullanici.Id));
    }

    [Theory]
    [InlineData(DenetimIslemi.GirisBasarili)]
    [InlineData(DenetimIslemi.GirisBasarisiz)]
    [InlineData(DenetimIslemi.Cikis)]
    [InlineData(DenetimIslemi.ParolaDegistirildi)]
    [InlineData(DenetimIslemi.HesapKilitlendi)]
    public async Task F36_Giris_Cikis_Parola_Ve_Kilit_Kayitlari_Islem_Sayilmaz(DenetimIslemi islem)
    {
        var kullanici = await KullaniciEkleAsync();
        await DenetimEkleAsync(islem, kullanici.Id);

        Assert.False(await IslemVarMiAsync(kullanici.Id));
    }

    [Theory]
    [InlineData(DenetimIslemi.FiyatOnaylandi)]
    [InlineData(DenetimIslemi.StokSayimiUygulandi)]
    [InlineData(DenetimIslemi.MalKabulYapildi)]
    [InlineData(DenetimIslemi.UrunEklendi)]
    [InlineData(DenetimIslemi.KullaniciEklendi)]
    public async Task F36_Is_Yapan_Kayitlar_Islem_Sayilir(DenetimIslemi islem)
    {
        var kullanici = await KullaniciEkleAsync();
        await DenetimEkleAsync(islem, kullanici.Id);

        Assert.True(await IslemVarMiAsync(kullanici.Id));
    }

    [Fact]
    public async Task F36_Baska_Kullanicinin_Islemi_Digerini_Etkilemez()
    {
        var ayse = await KullaniciEkleAsync("ayse.yilmaz");
        var can = await KullaniciEkleAsync("can.demir");
        await DenetimEkleAsync(DenetimIslemi.MalKabulYapildi, can.Id);

        Assert.False(await IslemVarMiAsync(ayse.Id));
        Assert.True(await IslemVarMiAsync(can.Id));
    }

    [Fact]
    public async Task F36_Olmayan_Kullanici_Icin_Islem_Kaydi_Yoktur()
    {
        Assert.False(await IslemVarMiAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task F36_SilAsync_Kullaniciyi_Veritabanindan_Kaldirir()
    {
        var kullanici = await KullaniciEkleAsync();

        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new KullaniciRepository(baglam);
            var okunan = await repo.GetirAsync(kullanici.Id);
            await repo.SilAsync(okunan!);
            await repo.KaydetAsync();
        }

        await using var kontrol = _veri.YeniBaglam();
        Assert.Null(await new KullaniciRepository(kontrol).GetirAsync(kullanici.Id));
        Assert.Equal(0, await kontrol.Kullanicilar.CountAsync());
    }

    [Fact]
    public async Task F36_Silinen_Kullanicinin_Adi_Yeniden_Kullanilabilir()
    {
        var kullanici = await KullaniciEkleAsync("ayse.yilmaz");
        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new KullaniciRepository(baglam);
            await repo.SilAsync((await repo.GetirAsync(kullanici.Id))!);
            await repo.KaydetAsync();
        }

        await KullaniciEkleAsync("ayse.yilmaz");

        await using var kontrol = _veri.YeniBaglam();
        Assert.NotNull(await new KullaniciRepository(kontrol).KullaniciAdiylaBulAsync("ayse.yilmaz"));
    }

    [Fact]
    public async Task F36_Silmek_Digerlerini_Silmez()
    {
        var ayse = await KullaniciEkleAsync("ayse.yilmaz");
        var can = await KullaniciEkleAsync("can.demir");

        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new KullaniciRepository(baglam);
            await repo.SilAsync((await repo.GetirAsync(ayse.Id))!);
            await repo.KaydetAsync();
        }

        await using var kontrol = _veri.YeniBaglam();
        var kalan = await new KullaniciRepository(kontrol).ListeleAsync();
        Assert.Equal(can.Id, Assert.Single(kalan).Id);
    }

    [Fact]
    public async Task F36_Silmek_Denetim_Kayitlarini_Silmez_Ama_Islem_Kaydi_Olan_Kullanici_Pasiflestirilir()
    {
        var kullanici = await KullaniciEkleAsync();
        await DenetimEkleAsync(DenetimIslemi.MalKabulYapildi, kullanici.Id);

        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new KullaniciRepository(baglam);
            var okunan = (await repo.GetirAsync(kullanici.Id))!;
            Assert.True(await repo.IslemKaydiVarMiAsync(okunan.Id));
            okunan.Pasiflestir();
            await repo.GuncelleAsync(okunan);
            await repo.KaydetAsync();
        }

        await using var kontrol = _veri.YeniBaglam();
        var sonra = await new KullaniciRepository(kontrol).GetirAsync(kullanici.Id);
        Assert.False(sonra!.Aktif);
        Assert.Equal(1, await kontrol.DenetimKayitlari.CountAsync());
    }

    [Fact]
    public async Task F36_Hatali_Giris_Sayaci_Ve_Kilit_Zamani_Kaydedilip_Okunur()
    {
        var kullanici = await KullaniciEkleAsync();
        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new KullaniciRepository(baglam);
            var okunan = (await repo.GetirAsync(kullanici.Id))!;
            for (var i = 0; i < Kullanici.EnFazlaHataliGiris; i++)
            {
                okunan.HataliGirisKaydet(Simdi);
            }
            await repo.GuncelleAsync(okunan);
            await repo.KaydetAsync();
        }

        await using var kontrol = _veri.YeniBaglam();
        var sonra = (await new KullaniciRepository(kontrol).GetirAsync(kullanici.Id))!;
        Assert.Equal(5, sonra.HataliGirisSayisi);
        Assert.Equal(Simdi.AddMinutes(5), sonra.KilitBitisZamani);
        Assert.True(sonra.KilitliMi(Simdi));
    }

    [Fact]
    public async Task F36_KilidiAc_Sonrasi_Sifirlanmis_Hal_Kaydedilir()
    {
        var kullanici = await KullaniciEkleAsync();
        await using (var baglam = _veri.YeniBaglam())
        {
            var repo = new KullaniciRepository(baglam);
            var okunan = (await repo.GetirAsync(kullanici.Id))!;
            for (var i = 0; i < 5; i++)
            {
                okunan.HataliGirisKaydet(Simdi);
            }
            okunan.KilidiAc();
            await repo.GuncelleAsync(okunan);
            await repo.KaydetAsync();
        }

        await using var kontrol = _veri.YeniBaglam();
        var sonra = (await new KullaniciRepository(kontrol).GetirAsync(kullanici.Id))!;
        Assert.Equal(0, sonra.HataliGirisSayisi);
        Assert.Null(sonra.KilitBitisZamani);
    }

    [Fact]
    public async Task F36_SilAsync_Bos_Kullaniciyi_Reddeder()
    {
        await using var baglam = _veri.YeniBaglam();

        await Assert.ThrowsAsync<ArgumentNullException>(() => new KullaniciRepository(baglam).SilAsync(null!));
    }
}
