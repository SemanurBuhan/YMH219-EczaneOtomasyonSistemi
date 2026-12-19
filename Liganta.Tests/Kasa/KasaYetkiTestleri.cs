using Liganta.Core.Kasalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Kasa;

public class KasaYetkiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 19, 7, 0, 0, DateTimeKind.Utc);

    private readonly SahteKasaRepository _kasalar = new();
    private readonly SahteDenetimKaydedici _denetim = new();

    private KasaServisi Servis(Rol rol)
    {
        var oturum = KimlikYardimcisi.OturumAc(rol);
        return new KasaServisi(_kasalar, new OturumYetkiDenetleyicisi(oturum), oturum, new SabitSaat(Simdi), _denetim);
    }

    private async Task AcikKasaHazirla()
    {
        await Servis(Rol.Eczaci).KasaAcAsync(500m);
        _denetim.Kayitlar.Clear();
    }

    [Theory]
    [InlineData(Rol.Eczaci)]
    [InlineData(Rol.Kalfa)]
    [InlineData(Rol.Muhasebeci)]
    public async Task E21_Kasa_Acma_Masraf_Ve_Para_Koyma_Her_Uc_Rolde_Yapilir(Rol rol)
    {
        var servis = Servis(rol);

        await servis.KasaAcAsync(100m);
        await servis.MasrafEkleAsync(10m, "kargo");
        await servis.ParaYatirAsync(20m);

        Assert.Equal(110m, _kasalar.Oturumlar.Single().KasadakiNakit);
    }

    [Theory]
    [InlineData(Rol.Eczaci, true)]
    [InlineData(Rol.Kalfa, false)]
    [InlineData(Rol.Muhasebeci, true)]
    public async Task E21_Para_Cekme_Yalniz_Kasa_Raporlari_Yetkisiyle_Yapilir(Rol rol, bool izinli)
    {
        await AcikKasaHazirla();
        var servis = Servis(rol);

        if (izinli)
        {
            await servis.ParaCekAsync(10m);
            Assert.Equal(490m, _kasalar.Oturumlar.Single().KasadakiNakit);
        }
        else
        {
            await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => servis.ParaCekAsync(10m));
            Assert.Empty(_kasalar.Oturumlar.Single().Hareketler);
        }
    }

    [Theory]
    [InlineData(Rol.Eczaci, true)]
    [InlineData(Rol.Kalfa, false)]
    [InlineData(Rol.Muhasebeci, true)]
    public async Task E21_Gun_Sonu_Yalniz_Kasa_Raporlari_Yetkisiyle_Yapilir(Rol rol, bool izinli)
    {
        await AcikKasaHazirla();
        var servis = Servis(rol);

        if (izinli)
        {
            var ozet = await servis.GunSonuYapAsync(500m);
            Assert.True(ozet.KapandiMi);
            Assert.Single(_denetim.Kayitlar);
        }
        else
        {
            await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => servis.GunSonuYapAsync(500m));
            await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => servis.GunSonuOzetiGetirAsync());
            await Assert.ThrowsAsync<YetkisizIslemHatasi>(
                () => servis.GecmisGunleriGetirAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));
            Assert.True(_kasalar.Oturumlar.Single().AcikMi);
            Assert.Empty(_denetim.Kayitlar);
        }
    }

    [Theory]
    [InlineData(Rol.Eczaci, true)]
    [InlineData(Rol.Kalfa, false)]
    [InlineData(Rol.Muhasebeci, true)]
    public async Task E21_Tahsilat_Yalniz_Cari_Ve_Veresiye_Yetkisiyle_Alinir(Rol rol, bool izinli)
    {
        await AcikKasaHazirla();
        var servis = Servis(rol);

        if (izinli)
        {
            await servis.TahsilatEkleAsync(OdemeTipi.Nakit, 10m);
            Assert.Single(_kasalar.Oturumlar.Single().Hareketler);
        }
        else
        {
            await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => servis.TahsilatEkleAsync(OdemeTipi.Nakit, 10m));
            Assert.Empty(_kasalar.Oturumlar.Single().Hareketler);
        }
    }

    [Fact]
    public async Task E21_Oturumsuz_Kullanici_Kasa_Acamaz()
    {
        var oturum = new OturumYoneticisi();
        var servis = new KasaServisi(_kasalar, new OturumYetkiDenetleyicisi(oturum), oturum, new SabitSaat(Simdi), _denetim);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => servis.KasaAcAsync(100m));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => servis.AcikKasaGetirAsync());
        Assert.Empty(_kasalar.Oturumlar);
    }

    [Fact]
    public async Task E21_Acik_Kasayi_Kalfa_Gorur_Ama_Gun_Sonu_Ozetini_Goremez()
    {
        await AcikKasaHazirla();
        var servis = Servis(Rol.Kalfa);

        Assert.NotNull(await servis.AcikKasaGetirAsync());
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => servis.GunSonuOzetiGetirAsync());
    }
}
