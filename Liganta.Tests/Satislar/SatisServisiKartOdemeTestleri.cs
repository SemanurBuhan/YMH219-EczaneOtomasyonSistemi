using Liganta.Core.DisSistemler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Satislar;

public class SatisServisiKartOdemeTestleri
{
    private static readonly DateTime Baslangic = new(2026, 12, 18, 10, 0, 0);
    private static readonly TimeSpan Bekleme = TimeSpan.FromSeconds(5);

    private readonly ZamanlayiciliSahteSaat _saat = new(Baslangic);
    private readonly SimulatorAyarlari _ayarlar = new();
    private readonly SahteUrunRepository _urunler = new();
    private readonly SahteStokRepository _stok = new();
    private readonly SahteSatisRepository _satislar = new();
    private readonly SahteDenetimKaydedici _denetim = new();
    private readonly OturumYoneticisi _oturum;
    private readonly SatisServisi _servis;

    public SatisServisiKartOdemeTestleri()
    {
        _ayarlar.YanitGecikmesi = TimeSpan.Zero;
        _oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        var cozucu = new KarekodCozucu();
        var stokServisi = new StokServisi(_urunler, _stok, cozucu, _saat);
        var pos = new ZamanAsimliPosServisi(new PosSimulatoru(_ayarlar, _saat), _saat);
        _servis = new SatisServisi(
            _satislar,
            _urunler,
            _stok,
            new SahteKarekodKutuRepository(_stok),
            stokServisi,
            cozucu,
            pos,
            new OturumYetkiDenetleyicisi(_oturum),
            _oturum,
            _saat,
            _denetim);
    }

    private (IlacDisiUrun Urun, StokPartisi Parti) UrunVeStokHazirla(int stok = 5, decimal fiyat = 100m)
    {
        var urun = new IlacDisiUrun("Deneme Ürünü", new Barkod("8699504010015"), fiyat, 20, 0, UrunKategorisi.Diger);
        _urunler.Urunler.Add(urun);
        var parti = new StokPartisi(urun.Id, "L1", new DateOnly(2027, 12, 31), stok, 50m, new DateTime(2026, 1, 1));
        _stok.Partiler.Add(parti);
        return (urun, parti);
    }

    private async Task<Satis> SepetHazirla(Urun urun, int miktar)
    {
        var satis = await _servis.YeniSatisBaslatAsync();
        await _servis.UrunEkleAsync(satis.Id, urun.Id, miktar);
        return satis;
    }

    [Fact]
    public async Task E08_Kart_Odemesi_Onaylaninca_Satis_Tamamlanir_Ve_Stok_Duser()
    {
        var (urun, parti) = UrunVeStokHazirla(stok: 5);
        var satis = await SepetHazirla(urun, 2);

        var sonuc = await _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam).WaitAsync(Bekleme);

        Assert.True(sonuc.Basarili);
        Assert.True(sonuc.SatisTamamlandi);
        Assert.Equal(PosSonucTuru.Onaylandi, sonuc.PosSonucu);
        Assert.Equal(SatisDurumu.Tamamlandi, satis.Durum);
        Assert.Equal(3, parti.Miktar);
        var odeme = Assert.Single(satis.Odemeler);
        Assert.Equal(OdemeTipi.Kart, odeme.OdemeTipi);
        Assert.False(string.IsNullOrWhiteSpace(odeme.PosOnayKodu));
        Assert.Contains(_stok.Hareketler, h => h.Tur == StokHareketTuru.Satis && h.Miktar == -2);
    }

    [Fact]
    public async Task E08_Kart_Reddedilince_Satis_Acik_Kalir_Ve_Stok_Dusmez()
    {
        var (urun, parti) = UrunVeStokHazirla(stok: 5);
        var satis = await SepetHazirla(urun, 2);
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Ret);

        var sonuc = await _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam).WaitAsync(Bekleme);

        Assert.False(sonuc.Basarili);
        Assert.False(sonuc.SatisTamamlandi);
        Assert.Equal(PosSonucTuru.Reddedildi, sonuc.PosSonucu);
        Assert.Null(sonuc.Odeme);
        Assert.Contains("nakit alın", sonuc.Mesaj);
        Assert.True(satis.AcikMi);
        Assert.Empty(satis.Odemeler);
        Assert.Equal(satis.Toplam, sonuc.KalanTutar);
        Assert.Equal(5, parti.Miktar);
        Assert.Empty(_stok.Hareketler);
    }

    [Fact]
    public async Task E08_Pos_Cokunce_Satis_Acik_Kalir_Ve_Stok_Dusmez()
    {
        var (urun, parti) = UrunVeStokHazirla(stok: 5);
        var satis = await SepetHazirla(urun, 1);
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Cokus);

        var sonuc = await _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam).WaitAsync(Bekleme);

        Assert.False(sonuc.Basarili);
        Assert.Equal(PosSonucTuru.CihazHatasi, sonuc.PosSonucu);
        Assert.True(satis.AcikMi);
        Assert.Empty(satis.Odemeler);
        Assert.Equal(5, parti.Miktar);
    }

    [Fact]
    public async Task E08_Pos_Kilitlenince_Odeme_Beklerken_Cagri_Bloklanmaz()
    {
        var (urun, _) = UrunVeStokHazirla();
        var satis = await SepetHazirla(urun, 1);
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);

        var gorev = _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam);

        Assert.False(gorev.IsCompleted);
        Assert.True(satis.AcikMi);
        var baskaSatis = await _servis.YeniSatisBaslatAsync();
        Assert.NotEqual(satis.Id, baskaSatis.Id);
    }

    [Fact]
    public async Task E08_Pos_Kilitlenince_Zaman_Asimindan_Sonra_Satis_Acik_Kalir_Ve_Stok_Dusmez()
    {
        var (urun, parti) = UrunVeStokHazirla(stok: 5);
        var satis = await SepetHazirla(urun, 2);
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);
        var gorev = _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam);

        _saat.Ilerlet(ZamanAsimliPosServisi.VarsayilanZamanAsimi);
        var sonuc = await gorev.WaitAsync(Bekleme);

        Assert.False(sonuc.Basarili);
        Assert.Equal(PosSonucTuru.ZamanAsimi, sonuc.PosSonucu);
        Assert.Contains("ödeme alınmadı", sonuc.Mesaj);
        Assert.True(satis.AcikMi);
        Assert.Empty(satis.Odemeler);
        Assert.Equal(5, parti.Miktar);
    }

    [Fact]
    public async Task E08_Zaman_Asimindan_Sonra_Ayni_Satis_Nakitle_Tamamlanabilir()
    {
        var (urun, parti) = UrunVeStokHazirla(stok: 5);
        var satis = await SepetHazirla(urun, 2);
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);
        var gorev = _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam);
        _saat.Ilerlet(ZamanAsimliPosServisi.VarsayilanZamanAsimi);
        await gorev.WaitAsync(Bekleme);

        var sonuc = await _servis.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, satis.Toplam);

        Assert.True(sonuc.SatisTamamlandi);
        Assert.Equal(3, parti.Miktar);
    }

    [Fact]
    public async Task E08_Iptal_Edilen_Kart_Odemesi_Satisi_Acik_Birakir()
    {
        var (urun, parti) = UrunVeStokHazirla(stok: 5);
        var satis = await SepetHazirla(urun, 1);
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);
        using var iptal = new CancellationTokenSource();
        var gorev = _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam, iptal.Token);

        await iptal.CancelAsync();
        var sonuc = await gorev.WaitAsync(Bekleme);

        Assert.False(sonuc.Basarili);
        Assert.Equal(PosSonucTuru.IptalEdildi, sonuc.PosSonucu);
        Assert.Contains("iptal edildi", sonuc.Mesaj);
        Assert.True(satis.AcikMi);
        Assert.Equal(5, parti.Miktar);
    }

    [Fact]
    public async Task E08_Gecikmeli_Pos_Yaniti_Beklenirken_Satis_Tamamlanmaz_Sonra_Tamamlanir()
    {
        var (urun, parti) = UrunVeStokHazirla(stok: 5);
        var satis = await SepetHazirla(urun, 1);
        _ayarlar.YanitGecikmesi = TimeSpan.FromSeconds(2);

        var gorev = _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam);

        Assert.False(gorev.IsCompleted);
        Assert.Equal(5, parti.Miktar);
        _saat.Ilerlet(TimeSpan.FromSeconds(2));
        var sonuc = await gorev.WaitAsync(Bekleme);
        Assert.True(sonuc.SatisTamamlandi);
        Assert.Equal(4, parti.Miktar);
    }

    [Fact]
    public async Task E08_Kart_Odemesinden_Once_Stok_Yetersizse_Pos_Cagrilmaz()
    {
        var (urun, parti) = UrunVeStokHazirla(stok: 3);
        var satis = await SepetHazirla(urun, 3);
        parti.Dus(2);
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);

        var gorev = _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam);

        await Assert.ThrowsAsync<Liganta.Core.Stok.Hatalar.YetersizStokHatasi>(() => gorev.WaitAsync(Bekleme));
        Assert.Equal(0, _saat.BekleyenZamanlayiciSayisi);
        Assert.Empty(satis.Odemeler);
    }

    [Fact]
    public async Task E08_Kismi_Kart_Odemesi_Satisi_Tamamlamaz_Kalan_Tutari_Soyler()
    {
        var (urun, parti) = UrunVeStokHazirla(stok: 5, fiyat: 100m);
        var satis = await SepetHazirla(urun, 2);
        var yarisi = decimal.Round(satis.Toplam / 2, 2);

        var sonuc = await _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, yarisi).WaitAsync(Bekleme);

        Assert.True(sonuc.Basarili);
        Assert.False(sonuc.SatisTamamlandi);
        Assert.Equal(satis.Toplam - yarisi, sonuc.KalanTutar);
        Assert.True(satis.AcikMi);
        Assert.Equal(5, parti.Miktar);
    }

    [Fact]
    public async Task E08_Kalan_Tutardan_Fazla_Kart_Odemesi_Reddedilir_Ve_Pos_Cagrilmaz()
    {
        var (urun, _) = UrunVeStokHazirla();
        var satis = await SepetHazirla(urun, 1);
        _ayarlar.DurumAyarla(DisSistemTuru.Pos, SimulatorDurumu.Kilitlenme);

        await Assert.ThrowsAsync<SatisHatasi>(() => _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam + 1));

        Assert.Equal(0, _saat.BekleyenZamanlayiciSayisi);
    }

    [Fact]
    public async Task E08_Kart_Ile_Kapanmis_Satis_Iptal_Edilemez()
    {
        var (urun, _) = UrunVeStokHazirla();
        var satis = await SepetHazirla(urun, 1);
        await _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam).WaitAsync(Bekleme);

        await Assert.ThrowsAsync<SatisHatasi>(() => _servis.IptalEtAsync(satis.Id));
    }

    [Fact]
    public async Task E08_Muhasebeci_Satis_Yapamaz_Kart_Odemesi_Alamaz()
    {
        var (urun, _) = UrunVeStokHazirla();
        var satis = await SepetHazirla(urun, 1);
        _oturum.Baslat(KimlikYardimcisi.KullaniciOlustur(Rol.Muhasebeci, "muhasebe.biri"), Baslangic);

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => _servis.OdemeAlAsync(satis.Id, OdemeTipi.Kart, satis.Toplam));
        Assert.Equal(0, _saat.BekleyenZamanlayiciSayisi);
    }
}
