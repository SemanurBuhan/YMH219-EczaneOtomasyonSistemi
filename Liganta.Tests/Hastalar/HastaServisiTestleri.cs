using Liganta.Core.Denetim;
using Liganta.Core.Hastalar;
using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Hastalar;

public class HastaServisiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc);

    private readonly SahteHastaRepository _hastalar = new();
    private readonly SahteDenetimKaydedici _denetim = new();

    private HastaServisi Servis(Rol rol)
    {
        var oturum = KimlikYardimcisi.OturumAc(rol);
        return new HastaServisi(_hastalar, new OturumYetkiDenetleyicisi(oturum), new AyarlanabilirSaat(Simdi), _denetim);
    }

    [Fact]
    public async Task Hasta_Eklenir_Denetime_Yazilir_Ve_Telefon_Duzenlenir()
    {
        var hasta = await Servis(Rol.Kalfa).EkleAsync(new HastaGirdisi("  mehmet   kaya ", "10000000146", "0532 123 45 67", null));

        Assert.Equal("mehmet kaya", hasta.AdSoyad);
        Assert.Equal("5321234567", hasta.Telefon!.Deger);
        Assert.Contains(_denetim.Kayitlar, k => k.Islem == DenetimIslemi.HastaEklendi);
    }

    [Fact]
    public async Task Ayni_Tc_Ikinci_Hastaya_Verilemez()
    {
        var servis = Servis(Rol.Kalfa);
        await servis.EkleAsync(new HastaGirdisi("Mehmet Kaya", "10000000146", null, null));

        var hata = await Assert.ThrowsAsync<HastaHatasi>(() => servis.EkleAsync(new HastaGirdisi("Ali Demir", "10000000146", null, null)));

        Assert.Contains("Mehmet K.", hata.Message);
        Assert.Single(_hastalar.Hastalar);
    }

    [Fact]
    public async Task Gecersiz_Tc_Ve_Bos_Ad_Anlasilir_Mesajla_Reddedilir()
    {
        var servis = Servis(Rol.Kalfa);

        await Assert.ThrowsAsync<HastaHatasi>(() => servis.EkleAsync(new HastaGirdisi("Ali Demir", "12345678900", null, null)));
        await Assert.ThrowsAsync<HastaHatasi>(() => servis.EkleAsync(new HastaGirdisi("", null, null, null)));
    }

    [Fact]
    public async Task SMS_Izni_Telefon_Ve_Kvkk_Rizasiyla_Acilir_Riza_Sekli_Saklanir()
    {
        var servis = Servis(Rol.Kalfa);
        var hasta = await servis.EkleAsync(new HastaGirdisi("Mehmet Kaya", null, "5321234567", null));

        await servis.SmsIzniAyarlaAsync(hasta.Id, true, "Sözlü onay");

        Assert.True(hasta.SmsIzni);
        Assert.Equal("Sözlü onay", hasta.KvkkRizaSekli);
        await servis.SmsIzniAyarlaAsync(hasta.Id, false);
        Assert.False(hasta.SmsIzni);
    }

    [Fact]
    public async Task Telefonsuz_Hastaya_SMS_Izni_Acilamaz()
    {
        var servis = Servis(Rol.Kalfa);
        var hasta = await servis.EkleAsync(new HastaGirdisi("Mehmet Kaya", null, null, null));

        await Assert.ThrowsAsync<HastaHatasi>(() => servis.SmsIzniAyarlaAsync(hasta.Id, true));
    }

    [Fact]
    public async Task Muhasebeci_Hasta_Listesini_Gorur_Ama_Hasta_Ekleyemez()
    {
        var hasta = await Servis(Rol.Kalfa).EkleAsync(new HastaGirdisi("Mehmet Kaya", null, null, null));

        Assert.Single(await Servis(Rol.Muhasebeci).ListeGetirAsync(null));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => Servis(Rol.Muhasebeci).EkleAsync(new HastaGirdisi("Ali Demir", null, null, null)));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => Servis(Rol.Muhasebeci).PasiflestirAsync(hasta.Id));
    }
}
