using Liganta.Core.Denetim;
using Liganta.Core.Eczane;
using Liganta.Core.Hastalar;
using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Hastalar;

public class KronikIlacServisiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Bugun = new(2026, 12, 20);

    private readonly SahteKronikIlacRepository _ilaclar = new();
    private readonly SahteHastaRepository _hastalar = new();
    private readonly SahteEczaneBilgisiRepository _eczane = new() { Bilgi = new EczaneBilgisi("Kapitol Eczanesi", "Diyarbakır", "Bismil", Simdi) };
    private readonly SahteDenetimKaydedici _denetim = new();
    private readonly Hasta _hasta = new("Mehmet Kaya", TcKimlikNo.Olustur("10000000146"), TelefonNumarasi.Olustur("5321234567"), null, Simdi);

    public KronikIlacServisiTestleri()
    {
        _hastalar.Hastalar.Add(_hasta);
    }

    private KronikIlacServisi Servis(Rol rol)
    {
        var oturum = KimlikYardimcisi.OturumAc(rol);
        return new KronikIlacServisi(_ilaclar, _hastalar, _eczane, new OturumYetkiDenetleyicisi(oturum), new AyarlanabilirSaat(Simdi), _denetim);
    }

    [Fact]
    public async Task E13_Bitis_Listesi_Esik_Icindeki_Ilaclari_Tarihe_Gore_Verir()
    {
        var servis = Servis(Rol.Kalfa);
        await servis.EkleAsync(_hasta.Id, "Ator 20 mg", null, Bugun.AddDays(-25), 30, null);
        await servis.EkleAsync(_hasta.Id, "Glifor 1000 mg", null, Bugun.AddDays(-20), 30, null);
        await servis.EkleAsync(_hasta.Id, "Coversyl 5 mg", null, Bugun.AddDays(-1), 90, null);

        var bes = await servis.BitisListesiAsync(5);
        var otuz = await servis.BitisListesiAsync(30);

        Assert.Equal(["Ator 20 mg"], bes.Select(b => b.IlacAdi));
        Assert.Equal(["Ator 20 mg", "Glifor 1000 mg"], otuz.Select(b => b.IlacAdi).Take(2));
        Assert.Equal(5, bes[0].KalanGun);
        Assert.Contains(_denetim.Kayitlar, k => k.Islem == DenetimIslemi.KronikIlacEklendi);
    }

    [Fact]
    public async Task E13_Bitis_Tarihi_Gecmis_Ilac_Gecikti_Olarak_Listelenir()
    {
        var servis = Servis(Rol.Kalfa);
        await servis.EkleAsync(_hasta.Id, "Ator 20 mg", null, Bugun.AddDays(-33), 30, null);

        var satir = Assert.Single(await servis.BitisListesiAsync(5));

        Assert.Equal(KronikBitisDurumu.Gecikti, satir.Durum);
        Assert.Equal("3 gün önce bitti", satir.DurumMetni);
        Assert.True(satir.AlinabilirMi);
    }

    [Fact]
    public void E13_Ilac_Bitmesine_15_Gun_Kala_Alinabilir_16_Gun_Kala_Alinamaz()
    {
        var onBes = new KronikIlac(_hasta.Id, "Ator 20 mg", null, Bugun.AddDays(-15), 30, null, Bugun);
        var onAlti = new KronikIlac(_hasta.Id, "Glifor", null, Bugun.AddDays(-14), 30, null, Bugun);

        Assert.True(onBes.AlinabilirMi(Bugun));
        Assert.False(onAlti.AlinabilirMi(Bugun));
    }

    [Fact]
    public async Task E13_Esik_Yalnizca_Gecerli_Degerlerden_Ayarlanir_Ve_Saklanir()
    {
        var servis = Servis(Rol.Eczaci);

        await servis.EsikDegistirAsync(10);
        await Assert.ThrowsAsync<HastaHatasi>(() => servis.EsikDegistirAsync(7));

        Assert.Equal(10, await servis.EsikGetirAsync());
        Assert.Contains(_denetim.Kayitlar, k => k.Islem == DenetimIslemi.KronikEsikDegistirildi);
    }

    [Fact]
    public async Task Esigi_Kalfa_Degistiremez()
    {
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => Servis(Rol.Kalfa).EsikDegistirAsync(10));
    }

    [Fact]
    public async Task Ayni_Ilac_Ikinci_Kez_Eklenemez_Ve_Gecersiz_Sure_Reddedilir()
    {
        var servis = Servis(Rol.Kalfa);
        await servis.EkleAsync(_hasta.Id, "Ator 20 mg", null, Bugun, 30, null);

        await Assert.ThrowsAsync<HastaHatasi>(() => servis.EkleAsync(_hasta.Id, "ATOR 20 MG", null, Bugun, 30, null));
        await Assert.ThrowsAsync<HastaHatasi>(() => servis.EkleAsync(_hasta.Id, "Glifor", null, Bugun, 0, null));
    }

    [Fact]
    public async Task Yeni_Alim_Bitis_Tarihini_Ileri_Atar()
    {
        var servis = Servis(Rol.Kalfa);
        var ilac = await servis.EkleAsync(_hasta.Id, "Ator 20 mg", null, Bugun.AddDays(-30), 30, null);

        await servis.YeniAlimKaydetAsync(ilac.Id, Bugun, 30);

        Assert.Equal(Bugun.AddDays(30), ilac.TahminiBitis);
        Assert.Empty(await servis.BitisListesiAsync(5));
    }
}
