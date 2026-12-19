using Liganta.Core.Cariler;
using Liganta.Core.Denetim;
using Liganta.Core.Hastalar;
using Liganta.Core.Kasalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Cariler;

public class CariServisiTestleri
{
    private static readonly DateTime Baslangic = new(2026, 12, 19, 7, 0, 0, DateTimeKind.Utc);

    private readonly AyarlanabilirSaat _saat = new(Baslangic);
    private readonly SahteCariHesapRepository _cariler = new();
    private readonly SahteHastaRepository _hastalar = new();
    private readonly SahteKasaRepository _kasalar = new();
    private readonly SahteDenetimKaydedici _denetim = new();

    private CariServisi Servis(Rol rol)
    {
        var oturum = KimlikYardimcisi.OturumAc(rol);
        return new CariServisi(_cariler, _hastalar, _kasalar, new OturumYetkiDenetleyicisi(oturum), oturum, _saat, _denetim);
    }

    private async Task<(Hasta Hasta, CariHesapOzeti Hesap)> BorcluHastaAsync(decimal borc)
    {
        var hasta = new Hasta("Ayşe Yılmaz", TcKimlikNo.Olustur("10000000146"), null, null, Baslangic);
        await _hastalar.EkleAsync(hasta);
        var ozet = await Servis(Rol.Muhasebeci).HastaHesabiAcAsync(hasta.Id);
        var hesap = _cariler.Hesaplar.Single();
        var hareket = hesap.HareketEkle(CariHareketTuru.VeresiyeSatis, borc, Baslangic.AddHours(-1), Guid.NewGuid(), "Satış", Guid.NewGuid());
        await _cariler.HareketEkleAsync(hareket);
        return (hasta, ozet);
    }

    [Fact]
    public async Task E21_Tahsilat_Cari_Borcu_Dusurur_Ve_Kasaya_Yazilir()
    {
        var (_, ozet) = await BorcluHastaAsync(300m);

        var sonuc = await Servis(Rol.Muhasebeci).TahsilatAlAsync(ozet.Id, OdemeTipi.Nakit, 120m);

        Assert.Equal(180m, _cariler.Hesaplar.Single().Bakiye);
        Assert.Equal(KasaHareketTuru.NakitTahsilat, sonuc.KasaHareketi.Tur);
        Assert.Equal(120m, sonuc.KasaHareketi.Tutar);
        Assert.Equal(ozet.Id, sonuc.KasaHareketi.CariHesapId);
        Assert.Contains(_denetim.Kayitlar, k => k.Islem == DenetimIslemi.CariTahsilatAlindi);
    }

    [Fact]
    public async Task E21_Tahsilat_Borctan_Fazla_Reddedilir_Ve_Hicbir_Sey_Yazilmaz()
    {
        var (_, ozet) = await BorcluHastaAsync(100m);

        var hata = await Assert.ThrowsAsync<CariHatasi>(() => Servis(Rol.Muhasebeci).TahsilatAlAsync(ozet.Id, OdemeTipi.Nakit, 150m));

        Assert.Contains("tahsil edilemez", hata.Message);
        Assert.Equal(100m, _cariler.Hesaplar.Single().Bakiye);
        Assert.Empty(_kasalar.Oturumlar);
    }

    [Fact]
    public async Task Veresiye_Tahsilati_Yalnizca_Nakit_Ya_Da_Kartla_Alinir()
    {
        var (_, ozet) = await BorcluHastaAsync(100m);

        var hata = await Assert.ThrowsAsync<CariHatasi>(() => Servis(Rol.Muhasebeci).TahsilatAlAsync(ozet.Id, OdemeTipi.Veresiye, 50m));

        Assert.Contains("nakit ya da kartla", hata.Message);
    }

    [Fact]
    public async Task Ayni_Hastaya_Ikinci_Hesap_Acilamaz()
    {
        var (hasta, _) = await BorcluHastaAsync(10m);

        var hata = await Assert.ThrowsAsync<CariHatasi>(() => Servis(Rol.Muhasebeci).HastaHesabiAcAsync(hasta.Id));

        Assert.Single(_cariler.Hesaplar);
        Assert.Contains("hesap", hata.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Kalfa_Cari_Tahsilat_Alamaz()
    {
        var (_, ozet) = await BorcluHastaAsync(100m);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => Servis(Rol.Kalfa).TahsilatAlAsync(ozet.Id, OdemeTipi.Nakit, 10m));

        Assert.Equal(100m, _cariler.Hesaplar.Single().Bakiye);
    }

    [Fact]
    public async Task Ekstre_Yuruyen_Bakiyeyi_Gosterir()
    {
        var (_, ozet) = await BorcluHastaAsync(300m);
        var servis = Servis(Rol.Muhasebeci);
        await servis.TahsilatAlAsync(ozet.Id, OdemeTipi.Kart, 100m);

        var ekstre = await servis.EkstreGetirAsync(ozet.Id);

        Assert.Equal([300m, 200m], ekstre.Satirlar.Select(s => s.Bakiye).ToArray());
    }
}
