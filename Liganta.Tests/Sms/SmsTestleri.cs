using Liganta.Core.DisSistemler;
using Liganta.Core.Hastalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Sms;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Sms;

public class SmsTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc);
    private const string EczaneAdi = "Kapitol Eczanesi";

    private readonly SahteSmsMesajRepository _mesajlar = new();
    private readonly SahteHastaRepository _hastalar = new();
    private readonly SahteKronikIlacRepository _ilaclar = new();
    private readonly SahteDenetimKaydedici _denetim = new();
    private readonly SimulatorAyarlari _ayarlar = new();

    private Hasta IzinliHasta()
    {
        var hasta = new Hasta("Mehmet Kaya", TcKimlikNo.Olustur("10000000146"), TelefonNumarasi.Olustur("5321234567"), null, Simdi);
        hasta.KvkkRizasiAl(Simdi);
        hasta.SmsIzniDegistir(true);
        _hastalar.Hastalar.Add(hasta);
        return hasta;
    }

    private SmsServisi Servis(Rol rol = Rol.Kalfa)
    {
        var oturum = KimlikYardimcisi.OturumAc(rol);
        return new SmsServisi(_mesajlar, _hastalar, _ilaclar, new SmsSimulatoru(_ayarlar), new OturumYetkiDenetleyicisi(oturum), oturum, new AyarlanabilirSaat(Simdi), _denetim);
    }

    [Theory]
    [InlineData(SmsSablonTuru.RaporBitiyor)]
    [InlineData(SmsSablonTuru.IlacBitiyor)]
    [InlineData(SmsSablonTuru.EmanetHazir)]
    public void E14_Sablonlarda_Eczane_Adi_Ve_Yonlendirme_Yok(SmsSablonTuru tur)
    {
        var metin = SmsSablonlari.Metin(tur, "Mehmet Kaya", new DateOnly(2027, 1, 3));

        Assert.DoesNotContain("Kapitol", metin);
        Assert.DoesNotContain("kampanya", metin, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith(SmsSablonlari.IptalSatiri, metin);
        SmsSablonlari.IcerigiDenetle(metin, EczaneAdi);
    }

    [Fact]
    public void E14_Eczane_Adi_Ya_Da_Reklam_Iceren_Metin_Reddedilir()
    {
        Assert.Throws<SmsHatasi>(() => SmsSablonlari.IcerigiDenetle("Sayın Ali, Kapitol Eczanesi'ne bekleriz.", EczaneAdi));
        Assert.Throws<SmsHatasi>(() => SmsSablonlari.IcerigiDenetle("Yeni kampanya için bize gelin.", null));
    }

    [Fact]
    public async Task E14_Izinli_Hastaya_Hatirlatma_Gonderilir_Ve_Kayda_Yazilir()
    {
        var hasta = IzinliHasta();

        var mesaj = await Servis().HatirlatmaGonderAsync(hasta.Id, SmsSablonTuru.IlacBitiyor, new DateOnly(2027, 1, 3));

        Assert.Equal(SmsDurumu.Gonderildi, mesaj.Durum);
        Assert.Contains("03.01.2027", mesaj.Metin);
        Assert.Single(await Servis().GonderilenleriGetirAsync());
        Assert.Contains(_denetim.Kayitlar, k => k.Islem == Liganta.Core.Denetim.DenetimIslemi.SmsGonderildi);
    }

    [Fact]
    public async Task Izni_Olmayan_Hastaya_SMS_Gitmez()
    {
        var hasta = new Hasta("Ali Demir", null, TelefonNumarasi.Olustur("5321234567"), null, Simdi);
        _hastalar.Hastalar.Add(hasta);

        var hata = await Assert.ThrowsAsync<SmsHatasi>(() => Servis().HatirlatmaGonderAsync(hasta.Id, SmsSablonTuru.EmanetHazir, null));

        Assert.Contains("izni", hata.Message);
        Assert.Empty(_mesajlar.Mesajlar);
    }

    [Theory]
    [InlineData(SimulatorDurumu.Ret)]
    [InlineData(SimulatorDurumu.Cokus)]
    public async Task Simulator_Hata_Verirse_Mesaj_Hata_Durumuyla_Saklanir(SimulatorDurumu durum)
    {
        var hasta = IzinliHasta();
        _ayarlar.DurumAyarla(DisSistemTuru.Sms, durum);

        var mesaj = await Servis().HatirlatmaGonderAsync(hasta.Id, SmsSablonTuru.EmanetHazir, null);

        Assert.Equal(SmsDurumu.Hata, mesaj.Durum);
        Assert.False(string.IsNullOrWhiteSpace(mesaj.HataNedeni));
    }

    [Fact]
    public async Task E14_Iptal_Yaniti_SMS_Iznini_Kapatir()
    {
        var hasta = IzinliHasta();

        var kapandi = await Servis().GelenYanitiIsleAsync("0532 123 45 67", " iptal ");

        Assert.True(kapandi);
        Assert.False(hasta.SmsIzni);
        Assert.False(await Servis().GelenYanitiIsleAsync("5321234567", "merhaba"));
    }

    [Fact]
    public async Task Rapor_Ilactan_Once_Bitiyorsa_Rapor_Sablonu_Kullanilir()
    {
        var hasta = IzinliHasta();
        var ilac = new KronikIlac(hasta.Id, "Ator 20 mg", null, new DateOnly(2026, 12, 1), 40, new DateOnly(2026, 12, 25), new DateOnly(2026, 12, 20));
        _ilaclar.Ilaclar.Add(ilac);

        var mesaj = await Servis().KronikIlacHatirlatmasiGonderAsync(ilac.Id);

        Assert.Equal(SmsSablonTuru.RaporBitiyor, mesaj.Sablon);
    }

    [Fact]
    public async Task Muhasebeci_SMS_Gonderemez()
    {
        var hasta = IzinliHasta();

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => Servis(Rol.Muhasebeci).HatirlatmaGonderAsync(hasta.Id, SmsSablonTuru.EmanetHazir, null));
    }
}
