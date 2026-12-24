using Liganta.Core.DisSistemler;
using Liganta.Core.Receteler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Medula;

public class MedulaSimulatoruTestleri
{
    private static readonly DateTime Baslangic = new(2026, 12, 21, 7, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Bekleme = TimeSpan.FromSeconds(5);

    private readonly ZamanlayiciliSahteSaat _saat = new(Baslangic);
    private readonly SimulatorAyarlari _ayarlar = new() { YanitGecikmesi = TimeSpan.Zero };
    private readonly MedulaSimulatoru _simulator;
    private readonly ZamanAsimliMedulaServisi _medula;

    public MedulaSimulatoruTestleri()
    {
        _simulator = new MedulaSimulatoru(_ayarlar, _saat);
        _medula = new ZamanAsimliMedulaServisi(_simulator, _saat);
    }

    private static MedulaReceteIstegi Istek(string eReceteNo = "2FS2601", Guid? anahtar = null) =>
        new(anahtar ?? Guid.NewGuid(), eReceteNo, [new MedulaKutuBilgisi(Guid.NewGuid(), Guid.NewGuid(), "karekod", 120m)], 120m, 15m);

    [Fact]
    public async Task Onay_Durumunda_Demo_ERecetesi_Bugunun_Tarihiyle_Gelir()
    {
        var sonuc = await _medula.EReceteSorgulaAsync("1mk2601").WaitAsync(Bekleme);

        Assert.True(sonuc.OnaylandiMi);
        var bilgi = Assert.IsType<EReceteBilgisi>(sonuc.EReceteBilgisi);
        Assert.Equal("Mehmet Kaya", bilgi.HastaAdSoyad);
        Assert.Equal(new DateOnly(2026, 12, 21), bilgi.Tarih);
        Assert.Equal(KatilimStatusu.Emekli, bilgi.KatilimStatusu);
        Assert.All(bilgi.Ilaclar.Where(i => i.Rapor is not null), i => Assert.True(i.Rapor!.Bitis > bilgi.Tarih));
    }

    [Fact]
    public void Alti_Demo_Hastasinin_Hepsine_EReceteGelir_Ve_Mehmet_Kayanin_Uc_Recetesi_Var()
    {
        var bugun = new DateOnly(2026, 12, 21);
        var receteler = DemoEReceteleri.Numaralar.Select(n => DemoEReceteleri.Bul(n, bugun)!).ToList();

        Assert.Equal(6, receteler.Select(r => r.HastaAdSoyad).Distinct().Count());
        Assert.Equal(3, receteler.Count(r => r.HastaAdSoyad == "Mehmet Kaya"));
    }

    [Fact]
    public async Task Olmayan_ERecete_Bulunamadi_Diye_Reddedilir()
    {
        var sonuc = await _medula.EReceteSorgulaAsync("ZZZ9999").WaitAsync(Bekleme);

        Assert.Equal(MedulaSonucTuru.Reddedildi, sonuc.Tur);
        Assert.Contains("bulunamadı", sonuc.Mesaj);
    }

    [Fact]
    public async Task Onay_Durumunda_Provizyon_Verilir()
    {
        var sonuc = await _medula.ReceteKaydetAsync(Istek()).WaitAsync(Bekleme);

        Assert.True(sonuc.OnaylandiMi);
        Assert.StartsWith("PRV261221", sonuc.ProvizyonNo);
    }

    [Fact]
    public async Task Ret_Durumunda_Sorgu_Ve_Kayit_Reddedilir()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Ret);

        var sorgu = await _medula.EReceteSorgulaAsync("2FS2601").WaitAsync(Bekleme);
        var kayit = await _medula.ReceteKaydetAsync(Istek()).WaitAsync(Bekleme);

        Assert.Equal(MedulaSonucTuru.Reddedildi, sorgu.Tur);
        Assert.Equal(MedulaSonucTuru.Reddedildi, kayit.Tur);
        Assert.Null(kayit.ProvizyonNo);
        Assert.Contains("müstehaklığı", kayit.Mesaj);
    }

    [Fact]
    public async Task E10_Cokus_Durumunda_Baglanti_Yok_Doner_Ve_Hata_Disari_Sizmaz()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);

        await Assert.ThrowsAsync<MedulaBaglantiHatasi>(() => _simulator.ReceteKaydetAsync(Istek()));
        var sonuc = await _medula.ReceteKaydetAsync(Istek()).WaitAsync(Bekleme);

        Assert.Equal(MedulaSonucTuru.BaglantiYok, sonuc.Tur);
        Assert.True(sonuc.BaglantiSorunuMu);
        Assert.Equal(0, _simulator.KaydedilenReceteSayisi);
    }

    [Fact]
    public async Task E10_Kilitlenmede_19_Saniye_Bekler_20_Saniyede_Zaman_Asimi_Doner()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Kilitlenme);
        var gorev = _medula.ReceteKaydetAsync(Istek());

        _saat.Ilerlet(TimeSpan.FromSeconds(19));
        Assert.False(gorev.IsCompleted);

        _saat.Ilerlet(TimeSpan.FromSeconds(1));
        var sonuc = await gorev.WaitAsync(Bekleme);
        Assert.Equal(MedulaSonucTuru.ZamanAsimi, sonuc.Tur);
        Assert.True(sonuc.BaglantiSorunuMu);
        Assert.Contains("20 saniyedir yanıt vermiyor", sonuc.Mesaj);
    }

    [Fact]
    public async Task Bellek_Sifirlaninca_Karsilanan_Recete_Yeniden_Karsilanabilir()
    {
        await _medula.ReceteKaydetAsync(Istek()).WaitAsync(Bekleme);
        Assert.Equal(MedulaSonucTuru.Reddedildi, (await _medula.ReceteKaydetAsync(Istek()).WaitAsync(Bekleme)).Tur);

        _simulator.BellegiSifirla();

        Assert.Equal(0, _simulator.KaydedilenReceteSayisi);
        Assert.NotNull((await _medula.ReceteKaydetAsync(Istek()).WaitAsync(Bekleme)).ProvizyonNo);
    }

    [Fact]
    public async Task Kullanici_Iptal_Ederse_Iptal_Sonucu_Doner()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Kilitlenme);
        using var iptal = new CancellationTokenSource();
        var gorev = _medula.EReceteSorgulaAsync("2FS2601", iptal.Token);

        await iptal.CancelAsync();

        var sonuc = await gorev.WaitAsync(Bekleme);
        Assert.Equal(MedulaSonucTuru.IptalEdildi, sonuc.Tur);
    }

    [Fact]
    public async Task E10_Ayni_Islem_Tekrar_Gonderilirse_Ayni_Provizyon_Doner_Cift_Kayit_Olmaz()
    {
        var anahtar = Guid.NewGuid();

        var ilk = await _medula.ReceteKaydetAsync(Istek(anahtar: anahtar)).WaitAsync(Bekleme);
        var tekrar = await _medula.ReceteKaydetAsync(Istek(anahtar: anahtar)).WaitAsync(Bekleme);
        var baska = await _medula.ReceteKaydetAsync(Istek()).WaitAsync(Bekleme);

        Assert.Equal(ilk.ProvizyonNo, tekrar.ProvizyonNo);
        Assert.Equal(MedulaSonucTuru.Reddedildi, baska.Tur);
        Assert.Contains("daha önce karşılanmış", baska.Mesaj);
        Assert.Equal(1, _simulator.KaydedilenReceteSayisi);
    }

    [Fact]
    public async Task Karsilanan_EReceteyi_Tekrar_Sorgulamak_Reddedilir()
    {
        await _medula.ReceteKaydetAsync(Istek("3AD2601")).WaitAsync(Bekleme);

        var sonuc = await _medula.EReceteSorgulaAsync("3AD2601").WaitAsync(Bekleme);

        Assert.Equal(MedulaSonucTuru.Reddedildi, sonuc.Tur);
    }

    [Fact]
    public async Task E10_Hasta_Recete_Sorgusu_Coksede_Baglanti_Yok_Doner()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Medula, SimulatorDurumu.Cokus);

        var sonuc = await _medula.HastaninEReceteleriniSorgulaAsync("Mehmet Kaya", null, "1MK2601").WaitAsync(Bekleme);

        Assert.Equal(MedulaSonucTuru.BaglantiYok, sonuc.Tur);
        Assert.Null(sonuc.EReceteNolari);
    }

    [Fact]
    public async Task Yanit_Gecikmesi_Kadar_Bekler()
    {
        _ayarlar.YanitGecikmesi = TimeSpan.FromSeconds(2);
        var gorev = _medula.EReceteSorgulaAsync("4ZA2601");

        Assert.False(gorev.IsCompleted);
        _saat.Ilerlet(TimeSpan.FromSeconds(2));

        Assert.True((await gorev.WaitAsync(Bekleme)).OnaylandiMi);
    }
}
