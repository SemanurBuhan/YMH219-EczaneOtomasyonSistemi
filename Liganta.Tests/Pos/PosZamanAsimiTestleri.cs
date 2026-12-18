using Liganta.Core.DisSistemler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Pos;

public class PosZamanAsimiTestleri
{
    private static readonly DateTime Baslangic = new(2026, 12, 18, 10, 0, 0);
    private static readonly TimeSpan Bekleme = TimeSpan.FromSeconds(5);

    private readonly ZamanlayiciliSahteSaat _saat = new(Baslangic);
    private readonly SimulatorAyarlari _ayarlar = new();
    private readonly ZamanAsimliPosServisi _pos;

    public PosZamanAsimiTestleri()
    {
        _pos = new ZamanAsimliPosServisi(new PosSimulatoru(_ayarlar, _saat), _saat);
    }

    private static PosIstegi Istek(decimal tutar = 125.50m) => new(tutar, "S261218-0001");

    [Fact]
    public async Task E08_Onay_Durumunda_Odeme_Onaylanir_Ve_Onay_Kodu_Doner()
    {
        _ayarlar.YanitGecikmesi = TimeSpan.Zero;

        var sonuc = await _pos.OdemeCekAsync(Istek()).WaitAsync(Bekleme);

        Assert.Equal(PosSonucTuru.Onaylandi, sonuc.Tur);
        Assert.True(sonuc.OnaylandiMi);
        Assert.False(string.IsNullOrWhiteSpace(sonuc.OnayKodu));
        Assert.Contains("125,50", sonuc.Mesaj.Replace('.', ','));
    }

    [Fact]
    public async Task E08_Ret_Durumunda_Odeme_Reddedilir_Ve_Mesaj_Ne_Yapilacagini_Soyler()
    {
        _ayarlar.YanitGecikmesi = TimeSpan.Zero;
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Ret);

        var sonuc = await _pos.OdemeCekAsync(Istek()).WaitAsync(Bekleme);

        Assert.Equal(PosSonucTuru.Reddedildi, sonuc.Tur);
        Assert.False(sonuc.OnaylandiMi);
        Assert.Null(sonuc.OnayKodu);
        Assert.Contains("başka bir kart isteyin ya da nakit alın", sonuc.Mesaj);
    }

    [Fact]
    public async Task E08_Cokus_Durumunda_Cihaz_Hatasi_Doner_Ve_Hata_Disari_Sizmaz()
    {
        _ayarlar.YanitGecikmesi = TimeSpan.Zero;
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Cokus);

        var sonuc = await _pos.OdemeCekAsync(Istek()).WaitAsync(Bekleme);

        Assert.Equal(PosSonucTuru.CihazHatasi, sonuc.Tur);
        Assert.Contains("ödeme alınmadı", sonuc.Mesaj);
        Assert.Contains("nakit alın", sonuc.Mesaj);
        Assert.Contains(_pos.CihazAdi, sonuc.Mesaj);
    }

    [Fact]
    public void E08_Yanit_Beklenirken_Cagri_Hemen_Doner_Ve_Gorev_Tamamlanmamistir()
    {
        _ayarlar.YanitGecikmesi = TimeSpan.FromSeconds(2);

        var gorev = _pos.OdemeCekAsync(Istek());

        Assert.False(gorev.IsCompleted);
    }

    [Fact]
    public async Task E08_Yanit_Gecikmesi_Dolunca_Bekleyen_Odeme_Onaylanir()
    {
        _ayarlar.YanitGecikmesi = TimeSpan.FromSeconds(2);
        var gorev = _pos.OdemeCekAsync(Istek());

        _saat.Ilerlet(TimeSpan.FromSeconds(1));
        Assert.False(gorev.IsCompleted);
        _saat.Ilerlet(TimeSpan.FromSeconds(1));
        var sonuc = await gorev.WaitAsync(Bekleme);

        Assert.True(sonuc.OnaylandiMi);
    }

    [Fact]
    public void E08_Kilitlenme_Durumunda_Cagri_Bloklanmaz_Gorev_Bekler()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);

        var gorev = _pos.OdemeCekAsync(Istek());

        Assert.False(gorev.IsCompleted);
    }

    [Fact]
    public async Task E08_Kilitlenme_Durumunda_29_Saniyede_Beklemeye_Devam_Eder()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);
        var gorev = _pos.OdemeCekAsync(Istek());

        _saat.Ilerlet(TimeSpan.FromSeconds(29));

        Assert.False(gorev.IsCompleted);
        _saat.Ilerlet(TimeSpan.FromSeconds(1));
        var sonuc = await gorev.WaitAsync(Bekleme);
        Assert.Equal(PosSonucTuru.ZamanAsimi, sonuc.Tur);
    }

    [Fact]
    public async Task E08_Kilitlenmede_Zaman_Asimi_Mesaji_Yol_Gosterir()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);
        var gorev = _pos.OdemeCekAsync(Istek());

        _saat.Ilerlet(ZamanAsimliPosServisi.VarsayilanZamanAsimi);
        var sonuc = await gorev.WaitAsync(Bekleme);

        Assert.False(sonuc.OnaylandiMi);
        Assert.Contains("30 saniyedir yanıt vermiyor", sonuc.Mesaj);
        Assert.Contains("ödeme alınmadı olarak işaretlendi", sonuc.Mesaj);
        Assert.Contains("nakit alın", sonuc.Mesaj);
        Assert.Contains("slip fişini saklayıp eczacıya haber verin", sonuc.Mesaj);
    }

    [Fact]
    public async Task E08_Ozel_Zaman_Asimi_Suresi_Kullanilir()
    {
        var pos = new ZamanAsimliPosServisi(new PosSimulatoru(_ayarlar, _saat), _saat, TimeSpan.FromSeconds(10));
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);
        var gorev = pos.OdemeCekAsync(Istek());

        _saat.Ilerlet(TimeSpan.FromSeconds(10));
        var sonuc = await gorev.WaitAsync(Bekleme);

        Assert.Equal(PosSonucTuru.ZamanAsimi, sonuc.Tur);
        Assert.Contains("10 saniyedir", sonuc.Mesaj);
    }

    [Fact]
    public async Task E08_Kullanici_Iptal_Edince_Iptal_Mesaji_Doner_Zaman_Asimi_Beklenmez()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);
        using var iptal = new CancellationTokenSource();
        var gorev = _pos.OdemeCekAsync(Istek(), iptal.Token);

        await iptal.CancelAsync();
        var sonuc = await gorev.WaitAsync(Bekleme);

        Assert.Equal(PosSonucTuru.IptalEdildi, sonuc.Tur);
        Assert.Contains("iptal edildi", sonuc.Mesaj);
        Assert.Contains("cihazdan da iptal edin", sonuc.Mesaj);
    }

    [Fact]
    public async Task E08_Zaman_Asimindan_Sonra_Bekleyen_Zamanlayici_Kalmaz()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);
        var gorev = _pos.OdemeCekAsync(Istek());
        _saat.Ilerlet(ZamanAsimliPosServisi.VarsayilanZamanAsimi);
        await gorev.WaitAsync(Bekleme);

        Assert.Equal(0, _saat.BekleyenZamanlayiciSayisi);
    }

    [Fact]
    public async Task E08_Durum_Odeme_Sirasinda_Degisse_Bile_Baslayan_Cagri_Eski_Durumla_Biter()
    {
        _ayarlar.YanitGecikmesi = TimeSpan.FromSeconds(2);
        var gorev = _pos.OdemeCekAsync(Istek());
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Ret);

        _saat.Ilerlet(TimeSpan.FromSeconds(2));
        var sonuc = await gorev.WaitAsync(Bekleme);

        Assert.True(sonuc.OnaylandiMi);
    }

    [Fact]
    public void E08_Pos_Istegi_Gecersiz_Tutar_Ve_Bos_Belge_No_Kabul_Etmez()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PosIstegi(0m, "S1"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PosIstegi(-5m, "S1"));
        Assert.Throws<ArgumentException>(() => new PosIstegi(10m, " "));
    }

    [Fact]
    public void E08_Zaman_Asimi_Sifir_Ya_Da_Negatif_Olamaz()
    {
        var ic = new PosSimulatoru(_ayarlar, _saat);

        Assert.Throws<ArgumentOutOfRangeException>(() => new ZamanAsimliPosServisi(ic, _saat, TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ZamanAsimliPosServisi(ic, _saat, TimeSpan.FromSeconds(-1)));
    }

    [Fact]
    public void E08_Simulator_Ayarlari_Varsayilan_Onay_Verir_Ve_Gecikme_Siniri_Vardir()
    {
        Assert.Equal(SimulatorDurumu.Onay, _ayarlar.DurumGetir(DisSistemTuru.Pos));
        Assert.Throws<ArgumentOutOfRangeException>(() => _ayarlar.YanitGecikmesi = TimeSpan.FromMinutes(2));
        Assert.Throws<ArgumentOutOfRangeException>(() => _ayarlar.YanitGecikmesi = TimeSpan.FromSeconds(-1));
    }

    [Fact]
    public void E08_VarsayilanaDon_Tum_Durumlari_Onaya_Ceker()
    {
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);
        _ayarlar.YanitGecikmesi = TimeSpan.Zero;

        _ayarlar.VarsayilanaDon();

        Assert.Equal(SimulatorDurumu.Onay, _ayarlar.DurumGetir(DisSistemTuru.Pos));
        Assert.Equal(SimulatorAyarlari.VarsayilanYanitGecikmesi, _ayarlar.YanitGecikmesi);
    }

    [Fact]
    public void E08_Durum_Degisince_Olay_Tetiklenir_Ayni_Durum_Olay_Uretmez()
    {
        var olaylar = new List<SimulatorDurumuDegistiOlayBilgisi>();
        _ayarlar.DurumDegisti += (_, e) => olaylar.Add(e);

        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Ret);
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Ret);

        var olay = Assert.Single(olaylar);
        Assert.Equal(DisSistemTuru.Pos, olay.Sistem);
        Assert.Equal(SimulatorDurumu.Onay, olay.Onceki);
        Assert.Equal(SimulatorDurumu.Ret, olay.Yeni);
    }

    [Fact]
    public void E08_Tanimsiz_Durum_Ya_Da_Sistem_Reddedilir()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _ayarlar.DurumAyarla(DisSistemTuru.Pos, (SimulatorDurumu)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => _ayarlar.DurumAyarla((DisSistemTuru)99, SimulatorDurumu.Onay));
    }
}
