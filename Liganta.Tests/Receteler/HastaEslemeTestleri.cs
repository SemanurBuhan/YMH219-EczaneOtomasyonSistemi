using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler;
using Liganta.Core.GidenKutusu;
using Liganta.Core.Hastalar;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Receteler;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Receteler;

public class HastaEslemeTestleri
{
    private const string Tc = "10000000146";
    private static readonly DateTime Simdi = new(2026, 12, 21, 7, 0, 0, DateTimeKind.Utc);

    private readonly SahteReceteRepository _receteler = new();
    private readonly SahteHastaRepository _hastalar = new();
    private readonly TcliMedula _medula = new();
    private readonly ReceteServisi _servis;

    public HastaEslemeTestleri()
    {
        var saat = new SabitSaat(Simdi);
        var giden = new SahteGidenKutusuRepository();
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        _servis = new ReceteServisi(_receteler, giden, new GidenKutusuServisi(giden, _receteler, _medula, saat), _hastalar, new SahteUrunRepository(),
            new SahteStokRepository(), new KarekodCozucu(), _medula, new OturumYetkiDenetleyicisi(oturum), oturum, saat);
    }

    private Hasta HastaEkle(string ad, string? tc = null)
    {
        var hasta = new Hasta(ad, tc is null ? null : TcKimlikNo.Olustur(tc), null, null, Simdi.AddDays(-10));
        _hastalar.Hastalar.Add(hasta);
        return hasta;
    }

    [Fact]
    public async Task Ayni_Adli_Iki_Hasta_Varsa_Recete_Kendiliginden_Baglanmaz_Secim_Istenir()
    {
        HastaEkle("Mehmet Kaya");
        var ikinci = HastaEkle("Mehmet Kaya");

        var sonuc = await _servis.EReceteSorgulaAsync("1MK2601");

        Assert.True(sonuc.HastaSecilmeliMi);
        Assert.Null(sonuc.Recete);
        Assert.Empty(_receteler.Receteler);

        var secimli = await _servis.EReceteSorgulaAsync("1MK2601", ikinci.Id);
        Assert.Equal(ikinci.Id, secimli.Recete!.HastaId);
    }

    [Fact]
    public async Task TC_Gelen_Recete_TC_Ile_Eslenir_Ayni_Adli_Baska_Hastaya_Baglanmaz()
    {
        HastaEkle("Mehmet Kaya");
        var tcli = HastaEkle("Mehmet Kaya", Tc);
        _medula.HastaTc = Tc;

        var sonuc = await _servis.EReceteSorgulaAsync("1MK2601");

        Assert.Equal(tcli.Id, sonuc.Recete!.HastaId);
    }

    [Fact]
    public async Task Baska_TC_li_Ayni_Adli_Hastaya_Baglanmaz_Yeni_Hasta_Acilir()
    {
        var baskasi = HastaEkle("Mehmet Kaya", "10000000078");
        _medula.HastaTc = Tc;

        var sonuc = await _servis.EReceteSorgulaAsync("1MK2601");

        Assert.NotEqual(baskasi.Id, sonuc.Recete!.HastaId);
        Assert.Equal(2, _hastalar.Hastalar.Count);
        Assert.Equal(Tc, _hastalar.Hastalar.Single(h => h.Id == sonuc.Recete.HastaId).TcKimlikNo?.Deger);
    }

    [Fact]
    public async Task Yeni_Acilan_Hastaya_EReceteden_Gelen_Dogum_Tarihi_Yazilir()
    {
        _medula.DogumTarihi = new DateOnly(2018, 5, 4);

        var sonuc = await _servis.EReceteSorgulaAsync("1MK2601");

        var hasta = _hastalar.Hastalar.Single(h => h.Id == sonuc.Recete!.HastaId);
        Assert.Equal(new DateOnly(2018, 5, 4), hasta.DogumTarihi);
        Assert.Equal(8, hasta.Yas(new DateOnly(2026, 12, 21)));
    }

    private sealed class TcliMedula : IMedulaServisi
    {
        public string? HastaTc { get; set; }

        public DateOnly? DogumTarihi { get; set; }

        public string SistemAdi => "MEDULA";

        public Task<MedulaSonucu> EReceteSorgulaAsync(string eReceteNo, CancellationToken iptal = default) =>
            Task.FromResult(MedulaSonucu.Sorgulandi(DemoEReceteleri.Bul(eReceteNo, new DateOnly(2026, 12, 21))! with { HastaTcKimlikNo = HastaTc, HastaDogumTarihi = DogumTarihi }));

        public Task<MedulaSonucu> HastaninEReceteleriniSorgulaAsync(string hastaAdSoyad, string? tcKimlikNo, string acikEReceteNo, CancellationToken iptal = default) =>
            Task.FromResult(MedulaSonucu.HastaReceteleri([]));

        public Task<MedulaSonucu> ReceteKaydetAsync(MedulaReceteIstegi istek, CancellationToken iptal = default) =>
            Task.FromResult(MedulaSonucu.Onaylandi(istek.EReceteNo, "PRV1"));
    }
}
