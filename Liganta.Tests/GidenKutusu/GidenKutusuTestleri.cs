using Liganta.Core.DisSistemler;
using Liganta.Core.GidenKutusu;
using Liganta.Core.Hastalar;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Receteler;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.GidenKutusu;

public class GidenKutusuTestleri
{
    private const string GS = "\u001D";
    private static readonly DateTime Baslangic = new(2026, 12, 21, 7, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Bekleme = TimeSpan.FromSeconds(5);

    private readonly ZamanlayiciliSahteSaat _saat = new(Baslangic);
    private readonly SimulatorAyarlari _ayarlar = new() { YanitGecikmesi = TimeSpan.Zero };
    private readonly SahteReceteRepository _receteler = new();
    private readonly SahteGidenKutusuRepository _giden = new();
    private readonly SahteHastaRepository _hastalar = new();
    private readonly SahteUrunRepository _urunler = new();
    private readonly SahteStokRepository _stok = new();
    private readonly MedulaSimulatoru _simulator;
    private readonly GidenKutusuServisi _gidenKutusu;
    private readonly ReceteServisi _servis;
    private int _seri;

    public GidenKutusuTestleri()
    {
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        _simulator = new MedulaSimulatoru(_ayarlar, _saat);
        var medula = new ZamanAsimliMedulaServisi(_simulator, _saat);
        _gidenKutusu = new GidenKutusuServisi(_giden, _receteler, medula, _saat);
        _servis = new ReceteServisi(_receteler, _giden, _gidenKutusu, _hastalar, _urunler, _stok, new KarekodCozucu(), medula,
            new OturumYetkiDenetleyicisi(oturum), oturum, _saat);
        _hastalar.Hastalar.Add(new Hasta("Fatma Şahin", null, null, new DateOnly(1964, 3, 15), Baslangic.AddDays(-60)));
        IlacEkle("Delix 5 mg 28 tablet", "Ramipril", "C09AA05", "869911111111", 64.50m);
        IlacEkle("Norvasc 10 mg 30 tablet", "Amlodipin besilat", "C08CA01", "869922222222", 95.20m);
        IlacEkle("Euthyrox 100 mcg 50 tablet", "Levotiroksin sodyum", "H03AA01", "869933333333", 41.30m);
    }

    private void IlacEkle(string ad, string etken, string atc, string govde, decimal fiyat)
    {
        var ilac = new Ilac(ad, new Barkod(govde + Barkod.KontrolHanesiHesapla(govde)), fiyat, 10, 0, etken, ReceteTuru.Normal, atc);
        _urunler.Urunler.Add(ilac);
        _stok.Partiler.Add(new StokPartisi(ilac.Id, "LOT1", new DateOnly(2027, 12, 31), 20, fiyat / 2, Baslangic.AddDays(-10)));
    }

    private async Task<string> KutuOkutAsync(Guid receteId, string atc)
    {
        var ilac = _urunler.Urunler.OfType<Ilac>().Single(i => i.AtcKodu == atc);
        var parti = _stok.Partiler.First(p => p.UrunId == ilac.Id);
        var seri = $"SN{++_seri}";
        _stok.Kutular.Add(new KarekodKutu(ilac.Barkod, seri, "LOT1", new DateOnly(2027, 12, 31), parti.Id));
        var karekod = $"01{ilac.Barkod.Gtin14}1727123110LOT1{GS}21{seri}";
        await _servis.KarekodEsleAsync(receteId, karekod);
        return karekod;
    }

    private async Task<Recete> HazirReceteAsync(string no)
    {
        var recete = (await _servis.EReceteSorgulaAsync(no).WaitAsync(Bekleme)).Recete!;
        foreach (var kalem in recete.Kalemler)
        {
            await KutuOkutAsync(recete.Id, kalem.AtcKodu!);
        }
        return recete;
    }

    [Fact]
    public async Task E10_MEDULA_Coktugunde_Recete_Giden_Kutusuna_Alinir_Girilen_Bilgi_Kaybolmaz()
    {
        var recete = await HazirReceteAsync("2FS2601");
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);

        var sonuc = await _servis.KarsilaAsync(recete.Id).WaitAsync(Bekleme);

        Assert.True(sonuc.GidenKutusundaMi);
        Assert.True(sonuc.Recete.OdenebilirMi);
        Assert.Contains("bilgiler kaybolmaz", sonuc.Mesaj);
        var mesaj = Assert.Single(_giden.Mesajlar);
        Assert.True(mesaj.BekliyorMu);
        Assert.Equal(1, mesaj.DenemeSayisi);
        var istek = GidenKutusuServisi.IcerikOku(mesaj.Icerik)!;
        Assert.Equal("2FS2601", istek.EReceteNo);
        Assert.Equal(2, istek.Kutular.Count);
        Assert.Equal(recete.Kalemler.SelectMany(k => k.Kutular).Select(k => k.HamKarekod).Order(), istek.Kutular.Select(k => k.HamKarekod).Order());
        Assert.Equal(159.70m, istek.IlacToplami);
    }

    [Fact]
    public async Task E10_Baglanti_Donunce_Bekleyenler_Sirayla_Gonderilir_Ve_Provizyon_Alinir()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Onay);
        var ilk = await HazirReceteAsync("2FS2601");
        var ikinci = await HazirReceteAsync("3AD2601");
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);
        await _servis.KarsilaAsync(ilk.Id);
        _saat.Ilerlet(TimeSpan.FromSeconds(1));
        await _servis.KarsilaAsync(ikinci.Id);

        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Onay);
        var sonuc = await _gidenKutusu.BekleyenleriGonderAsync(zamaniBeklemeden: true).WaitAsync(Bekleme);

        Assert.Equal(2, sonuc.Gonderilen);
        Assert.Equal(0, sonuc.Bekleyen);
        Assert.Equal(ReceteDurumu.Karsilandi, ilk.Durum);
        Assert.Equal(ReceteDurumu.Karsilandi, ikinci.Durum);
        Assert.True(string.CompareOrdinal(ilk.ProvizyonNo, ikinci.ProvizyonNo) < 0);
        Assert.All(_giden.Mesajlar, m => Assert.Equal(GidenMesajDurumu.Gonderildi, m.Durum));
    }

    [Fact]
    public async Task E10_Ondeki_Mesaj_Gonderilemezse_Arkadaki_Atlanip_Gonderilmez_Sira_Bozulmaz()
    {
        var ilk = await HazirReceteAsync("2FS2601");
        var ikinci = await HazirReceteAsync("3AD2601");
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);

        await _servis.KarsilaAsync(ilk.Id);
        await _servis.KarsilaAsync(ikinci.Id);

        var ondeki = _giden.Mesajlar.Single(m => m.IlgiliKayitId == ilk.Id);
        var arkadaki = _giden.Mesajlar.Single(m => m.IlgiliKayitId == ikinci.Id);
        Assert.Equal(2, ondeki.DenemeSayisi);
        Assert.Equal(0, arkadaki.DenemeSayisi);
        Assert.True(arkadaki.BekliyorMu);
    }

    [Fact]
    public async Task E10_Kilitlenmede_20_Saniye_Sonra_Recete_Giden_Kutusunda_Kalir()
    {
        var recete = await HazirReceteAsync("3AD2601");
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Kilitlenme);

        var gorev = _servis.KarsilaAsync(recete.Id);
        _saat.Ilerlet(TimeSpan.FromSeconds(19));
        Assert.False(gorev.IsCompleted);
        _saat.Ilerlet(TimeSpan.FromSeconds(1));
        var sonuc = await gorev.WaitAsync(Bekleme);

        Assert.True(sonuc.GidenKutusundaMi);
        Assert.Contains("20 saniyedir yanıt vermiyor", sonuc.Mesaj);
        Assert.Single(_giden.Mesajlar, m => m.BekliyorMu);
    }

    [Fact]
    public async Task E10_Basarisiz_Denemeden_Sonra_Bekleme_Suresi_Dolmadan_Tekrar_Denenmez()
    {
        var recete = await HazirReceteAsync("3AD2601");
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);
        await _servis.KarsilaAsync(recete.Id);
        var mesaj = Assert.Single(_giden.Mesajlar);
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Onay);

        _saat.Ilerlet(TimeSpan.FromSeconds(4));
        var erken = await _gidenKutusu.BekleyenleriGonderAsync().WaitAsync(Bekleme);
        Assert.Equal(0, erken.Gonderilen);
        Assert.Equal(1, mesaj.DenemeSayisi);

        _saat.Ilerlet(TimeSpan.FromSeconds(1));
        var zamaninda = await _gidenKutusu.BekleyenleriGonderAsync().WaitAsync(Bekleme);
        Assert.Equal(1, zamaninda.Gonderilen);
        Assert.Equal(ReceteDurumu.Karsilandi, recete.Durum);
    }

    [Fact]
    public async Task E10_MEDULA_Kabul_Ettikten_Sonra_Program_Coktuyse_Tekrar_Gonderimde_Cift_Kayit_Olmaz()
    {
        var recete = await HazirReceteAsync("3AD2601");
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);
        await _servis.KarsilaAsync(recete.Id);
        var istek = GidenKutusuServisi.IcerikOku(_giden.Mesajlar[0].Icerik)!;
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Onay);
        var medulayaUlasan = await _simulator.ReceteKaydetAsync(istek);

        var sonuc = await _gidenKutusu.BekleyenleriGonderAsync(zamaniBeklemeden: true).WaitAsync(Bekleme);

        Assert.Equal(1, sonuc.Gonderilen);
        Assert.Equal(medulayaUlasan.ProvizyonNo, recete.ProvizyonNo);
        Assert.Equal(1, _simulator.KaydedilenReceteSayisi);
    }

    [Fact]
    public async Task E10_Ret_Gelirse_Recete_Reddedilir_Ve_Sira_Devam_Eder()
    {
        var ilk = await HazirReceteAsync("2FS2601");
        var ikinci = await HazirReceteAsync("3AD2601");
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);
        await _servis.KarsilaAsync(ilk.Id);
        await _servis.KarsilaAsync(ikinci.Id);

        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Ret);
        var sonuc = await _gidenKutusu.BekleyenleriGonderAsync(zamaniBeklemeden: true).WaitAsync(Bekleme);

        Assert.Equal(2, sonuc.Reddedilen);
        Assert.Equal(ReceteDurumu.Reddedildi, ilk.Durum);
        Assert.Contains("müstehaklığı", ilk.RetNedeni);
        Assert.False(ikinci.OdenebilirMi);
    }

    [Fact]
    public async Task Onay_Durumunda_Karsilama_Hemen_Provizyon_Alir()
    {
        var recete = await HazirReceteAsync("2FS2601");

        var sonuc = await _servis.KarsilaAsync(recete.Id).WaitAsync(Bekleme);

        Assert.True(sonuc.ProvizyonAlindiMi);
        Assert.Contains("Provizyon no", sonuc.Mesaj);
        Assert.Equal(sonuc.KatilimPayi.ToplamKatilimPayi, recete.ToplamKatilimPayi);
        await Assert.ThrowsAsync<ReceteHatasi>(() => _servis.KarsilaAsync(recete.Id));
    }

    [Fact]
    public async Task E10_Elle_Girilen_Recete_MEDULA_Yokken_Okutulup_Giden_Kutusuna_Alinir()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);
        var sorgu = await _servis.EReceteSorgulaAsync("2FS2601").WaitAsync(Bekleme);
        Assert.True(sorgu.ElleGirilebilirMi);

        var recete = await _servis.ElleReceteOlusturAsync(new ElleReceteGirdisi("2FS2601", _hastalar.Hastalar[0].Id, "Dr. Kemal Aydın", "Kardiyoloji",
            new DateOnly(2026, 12, 21), ReceteTuru.Normal, KatilimStatusu.Emekli, [new ElleReceteKalemi("Ramipril 5 mg", "Ramipril", "C09AA05", "1x1", 1, 28)]));
        await KutuOkutAsync(recete.Id, "C09AA05");
        var sonuc = await _servis.KarsilaAsync(recete.Id).WaitAsync(Bekleme);

        Assert.True(recete.ElleGirildi);
        Assert.True(sonuc.GidenKutusundaMi);
        Assert.Single(await _servis.DurumaGoreGetirAsync(ReceteDurumu.GidenKutusunda));
    }

    [Fact]
    public async Task Ayni_Anda_Ikinci_Gonderim_Beklemez_Zaten_Gonderiliyor_Der()
    {
        var recete = await HazirReceteAsync("3AD2601");
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);
        await _servis.KarsilaAsync(recete.Id);
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Kilitlenme);

        var ilk = _gidenKutusu.BekleyenleriGonderAsync(zamaniBeklemeden: true);
        var ikinci = await _gidenKutusu.BekleyenleriGonderAsync(zamaniBeklemeden: true).WaitAsync(Bekleme);
        _saat.Ilerlet(ZamanAsimliMedulaServisi.VarsayilanZamanAsimi);
        await ilk.WaitAsync(Bekleme);

        Assert.True(ikinci.BaskaGonderimSuruyordu);
    }

    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 10)]
    [InlineData(4, 40)]
    [InlineData(10, 300)]
    public void E10_Yeniden_Deneme_Suresi_Ustel_Artar_Ve_Bes_Dakikayi_Gecmez(int deneme, int saniye)
    {
        Assert.Equal(TimeSpan.FromSeconds(saniye), GidenMesaj.BeklemeSuresi(deneme));
    }

    [Fact]
    public void Sonuclanan_Mesaj_Tekrar_Sonuclandirilamaz()
    {
        var mesaj = new GidenMesaj(GidenMesajTuru.MedulaReceteKaydi, Guid.NewGuid(), "{}", Baslangic);
        mesaj.Gonderildi("PRV1", Baslangic);

        Assert.Throws<InvalidOperationException>(() => mesaj.Reddedildi("x", Baslangic));
        Assert.Throws<ArgumentException>(() => new GidenMesaj(GidenMesajTuru.MedulaReceteKaydi, Guid.NewGuid(), " ", Baslangic));
    }
}
