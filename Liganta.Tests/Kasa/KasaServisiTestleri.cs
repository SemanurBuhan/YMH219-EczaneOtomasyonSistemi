using Liganta.Core.Denetim;
using Liganta.Core.DisSistemler;
using Liganta.Core.Kalicilik;
using Liganta.Core.Karekod;
using Liganta.Core.Kasalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Kasa;

public class KasaServisiTestleri
{
    private static readonly DateTime Baslangic = new(2026, 12, 19, 7, 0, 0, DateTimeKind.Utc);

    private readonly AyarlanabilirSaat _saat = new(Baslangic);
    private readonly SahteKasaRepository _kasalar = new();
    private readonly SahteDenetimKaydedici _denetim = new();

    private KasaServisi Servis(Rol rol)
    {
        var oturum = KimlikYardimcisi.OturumAc(rol);
        return new KasaServisi(_kasalar, new OturumYetkiDenetleyicisi(oturum), oturum, _saat, _denetim);
    }

    [Fact]
    public async Task E21_Kasa_Acilinca_Acilis_Nakdi_Yazilir_Ve_Denetime_Girer()
    {
        var servis = Servis(Rol.Kalfa);

        var oturum = await servis.KasaAcAsync(250.5m);

        Assert.True(oturum.AcikMi);
        Assert.Equal(250.5m, oturum.AcilisNakdi);
        Assert.False(oturum.OtomatikAcildi);
        var kayit = Assert.Single(_denetim.Kayitlar);
        Assert.Equal(DenetimIslemi.KasaAcildi, kayit.Islem);
        Assert.Contains("₺250,50", kayit.Aciklama);
    }

    [Fact]
    public async Task E21_Ikinci_Kasa_Ac_Reddedilir()
    {
        var servis = Servis(Rol.Kalfa);
        await servis.KasaAcAsync(100m);

        var hata = await Assert.ThrowsAsync<KasaHatasi>(() => servis.KasaAcAsync(50m));

        Assert.Contains("zaten açık", hata.Message);
        Assert.Single(_kasalar.Oturumlar);
    }

    [Fact]
    public async Task E21_Gun_Sonundan_Sonra_Yeni_Kasa_Acilabilir()
    {
        var servis = Servis(Rol.Eczaci);
        await servis.KasaAcAsync(100m);
        await servis.GunSonuYapAsync(100m);

        var yeni = await servis.KasaAcAsync(80m);

        Assert.True(yeni.AcikMi);
        Assert.Equal(2, _kasalar.Oturumlar.Count);
    }

    [Fact]
    public async Task E21_Eksi_Acilis_Nakdi_Reddedilir_Ve_Kayit_Olmaz()
    {
        var servis = Servis(Rol.Kalfa);

        await Assert.ThrowsAsync<KasaHatasi>(() => servis.KasaAcAsync(-5m));

        Assert.Empty(_kasalar.Oturumlar);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task E21_Iki_Kasa_Ayni_Anda_Acarsa_Kaybeden_Zaten_Acik_Mesaji_Alir()
    {
        var servis = Servis(Rol.Kalfa);
        _kasalar.BenzersizlikHatasiVerilecekKaydetSayisi = 1;
        _kasalar.YarisKaybedildi = () => _kasalar.Oturumlar.Add(new KasaOturumu(0m, Guid.NewGuid(), Baslangic));

        var hata = await Assert.ThrowsAsync<KasaHatasi>(() => servis.KasaAcAsync(10m));

        Assert.Contains("zaten açık", hata.Message);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task E21_Masraf_Acik_Kasa_Yokken_Hata_Verir()
    {
        var servis = Servis(Rol.Kalfa);

        var hata = await Assert.ThrowsAsync<KasaHatasi>(() => servis.MasrafEkleAsync(20m, "kargo"));

        Assert.Contains("Kasa açık değil", hata.Message);
        Assert.Empty(_kasalar.Oturumlar);
    }

    [Fact]
    public async Task E21_Para_Cekme_Ve_Para_Koyma_Acik_Kasa_Yokken_Hata_Verir()
    {
        await Assert.ThrowsAsync<KasaHatasi>(() => Servis(Rol.Muhasebeci).ParaCekAsync(10m));
        await Assert.ThrowsAsync<KasaHatasi>(() => Servis(Rol.Muhasebeci).ParaYatirAsync(10m));
        Assert.Empty(_kasalar.Oturumlar);
    }

    [Fact]
    public async Task E21_Masraf_Aciklamasiz_Reddedilir_Ve_Kaydedilmez()
    {
        var servis = Servis(Rol.Kalfa);
        var oturum = await servis.KasaAcAsync(100m);
        var kayitOnce = _denetim.Kayitlar.Count;

        await Assert.ThrowsAsync<KasaHatasi>(() => servis.MasrafEkleAsync(20m, " "));

        Assert.Empty(oturum.Hareketler);
        Assert.Equal(kayitOnce, _denetim.Kayitlar.Count);
    }

    [Fact]
    public async Task E21_Masraf_Kasadan_Duser_Ve_Denetime_Yazilir()
    {
        var servis = Servis(Rol.Kalfa);
        var oturum = await servis.KasaAcAsync(100m);

        var hareket = await servis.MasrafEkleAsync(20m, "kargo ücreti");

        Assert.Equal(KasaHareketTuru.Masraf, hareket.Tur);
        Assert.Equal(80m, oturum.KasadakiNakit);
        var kayit = _denetim.Kayitlar.Last();
        Assert.Equal(DenetimIslemi.KasaHareketiEklendi, kayit.Islem);
        Assert.Contains("₺20,00", kayit.Aciklama);
        Assert.Contains("kargo ücreti", kayit.Aciklama);
    }

    [Fact]
    public async Task E21_Kasadaki_Nakitten_Fazla_Masraf_Reddedilir()
    {
        var servis = Servis(Rol.Kalfa);
        var oturum = await servis.KasaAcAsync(50m);

        await Assert.ThrowsAsync<KasaHatasi>(() => servis.MasrafEkleAsync(50.01m, "kargo"));

        Assert.Empty(oturum.Hareketler);
    }

    [Fact]
    public async Task E21_Para_Koyma_Kasayi_Arttirir()
    {
        var servis = Servis(Rol.Kalfa);
        var oturum = await servis.KasaAcAsync(0m);

        await servis.ParaYatirAsync(300m, "çekmeceye bozuk para");

        Assert.Equal(300m, oturum.KasadakiNakit);
    }

    [Fact]
    public async Task E21_Para_Cekme_Kasayi_Azaltir()
    {
        var servis = Servis(Rol.Muhasebeci);
        var oturum = await servis.KasaAcAsync(300m);

        await servis.ParaCekAsync(120m);

        Assert.Equal(180m, oturum.KasadakiNakit);
    }

    [Fact]
    public async Task E21_Acik_Kasa_Yokken_Nakit_Satis_Kasayi_Sifirla_Otomatik_Acar()
    {
        var servis = Servis(Rol.Kalfa);
        var satis = SatisHazirla(OdemeTipi.Nakit, 75m);

        await servis.SatisTamamlandiAsync(satis);

        var oturum = Assert.Single(_kasalar.Oturumlar);
        Assert.True(oturum.OtomatikAcildi);
        Assert.Equal(0m, oturum.AcilisNakdi);
        var hareket = Assert.Single(oturum.Hareketler);
        Assert.Equal(KasaHareketTuru.NakitSatis, hareket.Tur);
        Assert.Equal(satis.Id, hareket.SatisId);
        var kayit = Assert.Single(_denetim.Kayitlar);
        Assert.Equal(DenetimIslemi.KasaAcildi, kayit.Islem);
        Assert.Contains("₺0,00", kayit.Aciklama);
    }

    [Fact]
    public async Task E21_Otomatik_Acilis_Yarista_Kaybedilirse_Yeniden_Denenir()
    {
        var servis = Servis(Rol.Kalfa);
        _kasalar.BenzersizlikHatasiVerilecekKaydetSayisi = 1;
        _kasalar.YarisKaybedildi = () => _kasalar.Oturumlar.Add(new KasaOturumu(40m, Guid.NewGuid(), Baslangic));

        await servis.SatisTamamlandiAsync(SatisHazirla(OdemeTipi.Nakit, 75m));

        var oturum = Assert.Single(_kasalar.Oturumlar);
        Assert.Equal(40m, oturum.AcilisNakdi);
        Assert.Single(oturum.Hareketler);
    }

    [Fact]
    public async Task E21_Otomatik_Acilis_Surekli_Yarista_Kaybedilirse_Anlasilir_Hata_Verir()
    {
        var servis = Servis(Rol.Kalfa);
        _kasalar.BenzersizlikHatasiVerilecekKaydetSayisi = KasaServisi.OtomatikAcmaDenemeSayisi;

        var hata = await Assert.ThrowsAsync<KasaHatasi>(() => servis.SatisTamamlandiAsync(SatisHazirla(OdemeTipi.Nakit, 75m)));

        Assert.Contains("yeniden deneyin", hata.Message);
    }

    [Fact]
    public async Task E21_Karma_Odemeli_Satis_Nakit_Ve_Kart_Olarak_Iki_Hareket_Yazar()
    {
        var servis = Servis(Rol.Kalfa);
        await servis.KasaAcAsync(100m);
        var satis = SatisHazirla(OdemeTipi.Nakit, 30m, OdemeTipi.Kart, 70m);

        await servis.SatisTamamlandiAsync(satis);

        var oturum = Assert.Single(_kasalar.Oturumlar);
        Assert.Equal(2, oturum.Hareketler.Count);
        Assert.Equal(30m, oturum.Hareketler.Single(h => h.Tur == KasaHareketTuru.NakitSatis).Tutar);
        Assert.Equal(70m, oturum.Hareketler.Single(h => h.Tur == KasaHareketTuru.KartSatis).Tutar);
        Assert.Equal(130m, oturum.KasadakiNakit);
        Assert.Equal(70m, oturum.KartToplami);
    }

    [Fact]
    public async Task E21_Ayni_Satis_Iki_Kez_Bildirilirse_Kasaya_Bir_Kez_Yazilir()
    {
        var servis = Servis(Rol.Kalfa);
        await servis.KasaAcAsync(0m);
        var satis = SatisHazirla(OdemeTipi.Nakit, 60m);

        await servis.SatisTamamlandiAsync(satis);
        await servis.SatisTamamlandiAsync(satis);

        Assert.Single(_kasalar.Oturumlar.Single().Hareketler);
        Assert.Equal(60m, _kasalar.Oturumlar.Single().KasadakiNakit);
    }

    [Fact]
    public async Task E21_Ayni_Satisin_Iki_Nakit_Odemesi_Tek_Hareket_Olarak_Toplanir()
    {
        var servis = Servis(Rol.Kalfa);
        var satis = SatisHazirla(OdemeTipi.Nakit, 20m, OdemeTipi.Nakit, 30m);

        await servis.SatisTamamlandiAsync(satis);

        var hareket = Assert.Single(_kasalar.Oturumlar.Single().Hareketler);
        Assert.Equal(50m, hareket.Tutar);
    }

    [Fact]
    public async Task E21_Veresiye_Odemesi_Kasaya_Yazilmaz()
    {
        var servis = Servis(Rol.Kalfa);
        var satis = SatisHazirla(OdemeTipi.Veresiye, 90m, hastali: true);

        await servis.SatisTamamlandiAsync(satis);

        Assert.Empty(_kasalar.Oturumlar);
        Assert.Empty(_denetim.Kayitlar);
    }

    [Fact]
    public async Task E21_Satis_Nakit_Ve_Veresiye_Ise_Yalniz_Nakit_Yazilir()
    {
        var servis = Servis(Rol.Kalfa);
        var satis = SatisHazirla(OdemeTipi.Nakit, 40m, OdemeTipi.Veresiye, 60m, hastali: true);

        await servis.SatisTamamlandiAsync(satis);

        var hareket = Assert.Single(_kasalar.Oturumlar.Single().Hareketler);
        Assert.Equal(40m, hareket.Tutar);
    }

    [Fact]
    public async Task E21_Satis_Servisi_Tamamlaninca_Kasa_Dinleyicisini_Cagirir()
    {
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        var yetki = new OturumYetkiDenetleyicisi(oturum);
        var kasaServisi = new KasaServisi(_kasalar, yetki, oturum, _saat, _denetim);
        var urunler = new SahteUrunRepository();
        var stok = new SahteStokRepository();
        var cozucu = new KarekodCozucu();
        var ayarlar = new SimulatorAyarlari { YanitGecikmesi = TimeSpan.Zero };
        var satisServisi = new SatisServisi(
            new SahteSatisRepository(),
            urunler,
            stok,
            new SahteKarekodKutuRepository(stok),
            new StokServisi(urunler, stok, cozucu, _saat),
            cozucu,
            new ZamanAsimliPosServisi(new PosSimulatoru(ayarlar, _saat), _saat),
            yetki,
            oturum,
            _saat,
            _denetim,
            [kasaServisi]);
        var urun = new IlacDisiUrun("Deneme Ürünü", new Barkod("8699504010015"), 100m, 20, 0, UrunKategorisi.Diger);
        urunler.Urunler.Add(urun);
        stok.Partiler.Add(new StokPartisi(urun.Id, "L1", new DateOnly(2027, 12, 31), 10, 50m, new DateTime(2026, 1, 1)));
        var satis = await satisServisi.YeniSatisBaslatAsync();
        await satisServisi.UrunEkleAsync(satis.Id, urun.Id, 2);

        await satisServisi.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, satis.Toplam).WaitAsync(TimeSpan.FromSeconds(5));

        var kasa = Assert.Single(_kasalar.Oturumlar);
        var hareket = Assert.Single(kasa.Hareketler);
        Assert.Equal(KasaHareketTuru.NakitSatis, hareket.Tur);
        Assert.Equal(200m, hareket.Tutar);
        Assert.Equal(satis.Id, hareket.SatisId);
    }

    [Fact]
    public async Task E21_Tahsilat_Nakit_Ve_Kart_Turune_Gore_Yazilir()
    {
        var servis = Servis(Rol.Muhasebeci);
        await servis.KasaAcAsync(0m);
        var cari = Guid.NewGuid();

        var nakit = await servis.TahsilatEkleAsync(OdemeTipi.Nakit, 100m, "borç", cari);
        var kart = await servis.TahsilatEkleAsync(OdemeTipi.Kart, 40m, null, cari);

        Assert.Equal(KasaHareketTuru.NakitTahsilat, nakit.Tur);
        Assert.Equal(KasaHareketTuru.KartTahsilat, kart.Tur);
        Assert.Equal(cari, nakit.CariHesapId);
        Assert.Equal(100m, _kasalar.Oturumlar.Single().KasadakiNakit);
    }

    [Fact]
    public async Task E21_Tahsilat_Veresiye_Ya_Da_Kurum_Tipiyle_Alinmaz()
    {
        var servis = Servis(Rol.Muhasebeci);

        await Assert.ThrowsAsync<KasaHatasi>(() => servis.TahsilatEkleAsync(OdemeTipi.Veresiye, 10m));
        await Assert.ThrowsAsync<KasaHatasi>(() => servis.TahsilatEkleAsync(OdemeTipi.Kurum, 10m));
    }

    [Fact]
    public async Task E21_Acik_Kasa_Yokken_Tahsilat_Kasayi_Otomatik_Acar()
    {
        var servis = Servis(Rol.Muhasebeci);

        await servis.TahsilatEkleAsync(OdemeTipi.Nakit, 100m);

        Assert.True(_kasalar.Oturumlar.Single().OtomatikAcildi);
        Assert.Equal(DenetimIslemi.KasaAcildi, _denetim.Kayitlar.First().Islem);
    }

    [Fact]
    public async Task E21_Gun_Sonu_Fazla_Sayimi_Yazar_Ve_Denetime_Girer()
    {
        var servis = Servis(Rol.Eczaci);
        await servis.KasaAcAsync(100m);
        await servis.ParaYatirAsync(50m);

        var ozet = await servis.GunSonuYapAsync(155m, 0m, "sayım");

        Assert.Equal(KasaFarkTuru.Fazla, ozet.FarkTuru);
        Assert.Equal(5m, ozet.SayimFarki);
        Assert.Equal(150m, ozet.BeklenenNakit);
        Assert.True(ozet.KapandiMi);
        var kayit = _denetim.Kayitlar.Last();
        Assert.Equal(DenetimIslemi.GunSonuYapildi, kayit.Islem);
        Assert.Contains("beklenen ₺150,00", kayit.Aciklama);
        Assert.Contains("sayılan ₺155,00", kayit.Aciklama);
        Assert.Contains("₺5,00 fazla", kayit.Aciklama);
    }

    [Fact]
    public async Task E21_Gun_Sonu_Eksik_Sayimi_Eksik_Olarak_Yazar()
    {
        var servis = Servis(Rol.Muhasebeci);
        await servis.KasaAcAsync(100m);

        var ozet = await servis.GunSonuYapAsync(90m);

        Assert.Equal(KasaFarkTuru.Eksik, ozet.FarkTuru);
        Assert.Equal(-10m, ozet.SayimFarki);
        Assert.Contains("₺10,00 eksik", _denetim.Kayitlar.Last().Aciklama);
    }

    [Fact]
    public async Task E21_Gun_Sonu_Fark_Yoksa_Yok_Olarak_Yazar()
    {
        var servis = Servis(Rol.Muhasebeci);
        await servis.KasaAcAsync(100m);

        var ozet = await servis.GunSonuYapAsync(100m);

        Assert.Equal(KasaFarkTuru.Yok, ozet.FarkTuru);
        Assert.Equal(0m, ozet.SayimFarki);
    }

    [Fact]
    public async Task E21_Gun_Sonu_Pos_Farkini_Hesaplar()
    {
        var servis = Servis(Rol.Muhasebeci);
        await servis.KasaAcAsync(0m);
        await servis.TahsilatEkleAsync(OdemeTipi.Kart, 300m);

        var ozet = await servis.GunSonuYapAsync(0m, 280m);

        Assert.Equal(300m, ozet.KartToplami);
        Assert.Equal(-20m, ozet.PosFarki);
    }

    [Fact]
    public async Task E21_Gun_Sonu_Acik_Kasa_Yokken_Hata_Verir()
    {
        var servis = Servis(Rol.Muhasebeci);

        await Assert.ThrowsAsync<KasaHatasi>(() => servis.GunSonuYapAsync(0m));
        Assert.Null(await servis.GunSonuOzetiGetirAsync());
    }

    [Fact]
    public async Task E21_Gun_Sonundan_Sonra_Hareket_Yazilamaz_Ve_Satis_Yeni_Kasa_Acar()
    {
        var servis = Servis(Rol.Eczaci);
        await servis.KasaAcAsync(100m);
        await servis.GunSonuYapAsync(100m);

        await Assert.ThrowsAsync<KasaHatasi>(() => servis.MasrafEkleAsync(10m, "kargo"));
        await servis.SatisTamamlandiAsync(SatisHazirla(OdemeTipi.Nakit, 20m));

        Assert.Equal(2, _kasalar.Oturumlar.Count);
        Assert.Single(_kasalar.Oturumlar, o => o.AcikMi);
    }

    [Fact]
    public async Task E21_Gun_Sonu_Cakisirsa_Anlasilir_Mesaj_Verilir()
    {
        var servis = Servis(Rol.Eczaci);
        await servis.KasaAcAsync(100m);
        var cakisan = new CakisanKasaRepository(_kasalar);
        var oturum = KimlikYardimcisi.OturumAc(Rol.Eczaci);
        var cakisanServis = new KasaServisi(cakisan, new OturumYetkiDenetleyicisi(oturum), oturum, _saat, _denetim);

        var hata = await Assert.ThrowsAsync<KasaHatasi>(() => cakisanServis.GunSonuYapAsync(100m));

        Assert.Contains("başka bir işlem", hata.Message);
    }

    [Fact]
    public async Task E21_Gecmis_Gunler_Tarih_Araligina_Gore_Gelir_Ve_Ters_Aralik_Reddedilir()
    {
        var servis = Servis(Rol.Muhasebeci);
        await servis.KasaAcAsync(100m);
        await servis.GunSonuYapAsync(100m);
        _saat.Ilerlet(TimeSpan.FromDays(1));
        await servis.KasaAcAsync(10m);

        var hepsi = await servis.GecmisGunleriGetirAsync(new DateOnly(2026, 12, 19), new DateOnly(2026, 12, 20));
        var ilkGun = await servis.GecmisGunleriGetirAsync(new DateOnly(2026, 12, 19), new DateOnly(2026, 12, 19));

        Assert.Equal(2, hepsi.Count);
        Assert.False(hepsi[0].KapandiMi);
        Assert.Single(ilkGun);
        await Assert.ThrowsAsync<KasaHatasi>(
            () => servis.GecmisGunleriGetirAsync(new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 19)));
    }

    private static Satis SatisHazirla(OdemeTipi birinci, decimal birinciTutar, OdemeTipi? ikinci = null, decimal ikinciTutar = 0m, bool hastali = false)
    {
        var satis = new Satis($"S-{Guid.NewGuid():N}"[..12], Baslangic, Guid.NewGuid(), hastali ? Guid.NewGuid() : null);
        satis.KalemEkle(Guid.NewGuid(), "Deneme", 1, birinciTutar + ikinciTutar, 20);
        satis.OdemeEkle(birinci, birinciTutar, Baslangic, birinci == OdemeTipi.Kart ? "ONAY1" : null);
        if (ikinci is { } tip)
        {
            satis.OdemeEkle(tip, ikinciTutar, Baslangic, tip == OdemeTipi.Kart ? "ONAY2" : null);
        }
        satis.Tamamla(Baslangic);
        return satis;
    }

    private sealed class CakisanKasaRepository : Liganta.Core.Arayuzler.IKasaRepository
    {
        private readonly SahteKasaRepository _asil;

        public CakisanKasaRepository(SahteKasaRepository asil) => _asil = asil;

        public Task<KasaOturumu?> AcikOturumGetirAsync(CancellationToken iptal = default) => _asil.AcikOturumGetirAsync(iptal);

        public Task<KasaOturumu?> GetirAsync(Guid kasaOturumuId, CancellationToken iptal = default) => _asil.GetirAsync(kasaOturumuId, iptal);

        public Task<IReadOnlyList<KasaOturumu>> OturumlariGetirAsync(DateOnly baslangic, DateOnly bitis, CancellationToken iptal = default)
            => _asil.OturumlariGetirAsync(baslangic, bitis, iptal);

        public Task EkleAsync(KasaOturumu oturum, CancellationToken iptal = default) => _asil.EkleAsync(oturum, iptal);

        public Task GuncelleAsync(KasaOturumu oturum, CancellationToken iptal = default) => _asil.GuncelleAsync(oturum, iptal);

        public Task<int> KaydetAsync(CancellationToken iptal = default) => throw new EszamanlilikHatasi();
    }
}
