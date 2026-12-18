using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.DisSistemler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Zaman;

public class OlayZamaniUtcTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc);

    private sealed class YakalayanDenetimRepository : IDenetimKaydiRepository
    {
        public List<DenetimKaydi> Kayitlar { get; } = [];

        public Task EkleAsync(DenetimKaydi kayit, CancellationToken iptal = default)
        {
            Kayitlar.Add(kayit);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<DenetimKaydi>> ListeleAsync(DenetimFiltresi filtre, CancellationToken iptal = default)
            => Task.FromResult<IReadOnlyList<DenetimKaydi>>(Kayitlar);

        public Task<int> KaydetAsync(CancellationToken iptal = default) => Task.FromResult(0);
    }

    [Fact]
    public async Task F38_Denetim_Kaydi_Utc_Zamanla_Yazilir()
    {
        var repo = new YakalayanDenetimRepository();
        var kaydedici = new DenetimKaydedici(repo, new OturumYoneticisi(), new SabitSaat(Simdi));

        await kaydedici.KaydetAsync(DenetimIslemi.AyarDegistirildi, "deneme");

        var kayit = Assert.Single(repo.Kayitlar);
        Assert.Equal(DateTimeKind.Utc, kayit.Tarih.Kind);
        Assert.Equal(Simdi, kayit.Tarih);
    }

    [Fact]
    public void F38_Denetim_Kaydi_Metni_Turkiye_Saatiyle_Yazilir()
    {
        var kayit = new DenetimKaydi(Simdi, DenetimIslemi.Cikis, null, "ayse.yilmaz");

        Assert.StartsWith("18.12.2026 13:00", kayit.ToString());
    }

    [Fact]
    public async Task F38_Giris_Son_Giris_Tarihini_Utc_Yazar_Ve_Oturum_Zamani_Utc_Olur()
    {
        var kullanicilar = new SahteKullaniciRepository();
        var kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "ayse.yilmaz");
        kullanicilar.Kullanicilar.Add(kullanici);
        var oturum = new OturumYoneticisi();
        var servis = new GirisServisi(kullanicilar, KimlikYardimcisi.HizliOzetleyici, oturum, new SabitSaat(Simdi), new SahteDenetimKaydedici());

        await servis.GirisYapAsync("ayse.yilmaz", KimlikYardimcisi.DenemeParolasi);

        Assert.Equal(DateTimeKind.Utc, kullanici.SonGirisTarihi!.Value.Kind);
        Assert.Equal(Simdi, kullanici.SonGirisTarihi);
        Assert.Equal(DateTimeKind.Utc, oturum.GirisZamani!.Value.Kind);
    }

    [Fact]
    public async Task F38_Hatali_Giris_Kilit_Bitisi_Utc_Olur()
    {
        var kullanicilar = new SahteKullaniciRepository();
        var kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "ayse.yilmaz");
        kullanicilar.Kullanicilar.Add(kullanici);
        var servis = new GirisServisi(kullanicilar, KimlikYardimcisi.HizliOzetleyici, new OturumYoneticisi(), new SabitSaat(Simdi), new SahteDenetimKaydedici());

        GirisSonucu? sonuc = null;
        for (var i = 0; i < Kullanici.EnFazlaHataliGiris; i++)
        {
            sonuc = await servis.GirisYapAsync("ayse.yilmaz", "YanlisParola1");
        }

        Assert.Equal(DateTimeKind.Utc, sonuc!.KilitBitisZamani!.Value.Kind);
        Assert.Equal(Simdi.AddMinutes(5), sonuc.KilitBitisZamani);
    }

    [Fact]
    public void F38_Kilit_Hata_Mesajindaki_Saat_Turkiye_Saatidir()
    {
        var kullanici = KimlikYardimcisi.KullaniciOlustur(Rol.Kalfa, "ayse.yilmaz");
        for (var i = 0; i < Kullanici.EnFazlaHataliGiris; i++)
        {
            kullanici.HataliGirisKaydet(Simdi);
        }

        var hata = Assert.Throws<InvalidOperationException>(() => kullanici.GirisKaydet(Simdi.AddMinutes(1)));

        Assert.Contains("13:05", hata.Message);
    }

    [Fact]
    public async Task F38_Ilk_Kurulum_Kayitlari_Utc_Zamanla_Yazar()
    {
        var kullanicilar = new SahteKullaniciRepository();
        var eczane = new SahteEczaneBilgisiRepository();
        var servis = new IlkKurulumServisi(kullanicilar, eczane, KimlikYardimcisi.HizliOzetleyici, new OturumYoneticisi(), new SabitSaat(Simdi), new SahteDenetimKaydedici());

        await servis.KurAsync(new IlkKurulumBilgisi("Çam Eczanesi", "Ankara", "Çankaya", "Zeynep Kaya", "zeynep.kaya", "Parola1234", "Parola1234"));

        var eczaci = Assert.Single(kullanicilar.Kullanicilar);
        Assert.Equal(DateTimeKind.Utc, eczaci.OlusturmaTarihi.Kind);
        Assert.Equal(DateTimeKind.Utc, eczaci.SonGirisTarihi!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, eczane.Bilgi!.OlusturmaTarihi.Kind);
    }

    [Fact]
    public async Task F38_Yeni_Kullanici_Olusturma_Tarihi_Utc_Olur()
    {
        var kullanicilar = new SahteKullaniciRepository();
        var oturum = KimlikYardimcisi.OturumAc(Rol.Eczaci);
        var servis = new KullaniciYonetimServisi(
            kullanicilar,
            new SahteKullaniciYonetimRepository(kullanicilar),
            KimlikYardimcisi.HizliOzetleyici,
            new OturumYetkiDenetleyicisi(oturum),
            oturum,
            new SabitSaat(Simdi),
            new SahteDenetimKaydedici());

        await servis.EkleAsync(new YeniKullaniciBilgisi("Mehmet Demir", "mehmet.demir", Rol.Kalfa, "Parola1234", "Parola1234"));

        var eklenen = Assert.Single(kullanicilar.Kullanicilar);
        Assert.Equal(DateTimeKind.Utc, eklenen.OlusturmaTarihi.Kind);
        Assert.Equal(Simdi, eklenen.OlusturmaTarihi);
    }

    private (StokServisi Servis, SahteUrunRepository Urunler, SahteStokRepository Stok, IlacDisiUrun Urun) StokKur(DateTime simdi)
    {
        var urunler = new SahteUrunRepository();
        var stok = new SahteStokRepository();
        var urun = new IlacDisiUrun("Deneme Ürünü", new Barkod("8699504010015"), 100m, 20, 0, UrunKategorisi.Diger);
        urunler.Urunler.Add(urun);
        return (new StokServisi(urunler, stok, new KarekodCozucu(), new SabitSaat(simdi)), urunler, stok, urun);
    }

    private static string Karekod(string skt) => $"0108699504010015" + $"17{skt}10LOT1\u001D21SN1";

    [Fact]
    public async Task F38_Stok_Girisi_Parti_Ve_Hareket_Zamanini_Utc_Yazar()
    {
        var (servis, _, stok, _) = StokKur(Simdi);

        await servis.KarekodlaGirisYapAsync(Karekod("271231"), 40m);

        var parti = Assert.Single(stok.Partiler);
        Assert.Equal(DateTimeKind.Utc, parti.GirisTarihi.Kind);
        Assert.Equal(DateTimeKind.Utc, Assert.Single(stok.Hareketler).Tarih.Kind);
    }

    [Fact]
    public async Task F38_Stok_Dusumu_Hareket_Zamanini_Utc_Yazar()
    {
        var (servis, _, stok, urun) = StokKur(Simdi);
        stok.Partiler.Add(new StokPartisi(urun.Id, "L1", new DateOnly(2027, 12, 31), 5, 50m, Simdi));

        await servis.StokDusAsync(urun.Id, 2);

        Assert.Equal(DateTimeKind.Utc, Assert.Single(stok.Hareketler).Tarih.Kind);
    }

    [Fact]
    public async Task F38_Miadi_Turkiye_Gunune_Gore_Hesaplanir_Utc_Gunune_Gore_Degil()
    {
        var gecenGece = new DateTime(2026, 12, 18, 21, 30, 0, DateTimeKind.Utc);
        var (servis, _, _, _) = StokKur(gecenGece);

        await Assert.ThrowsAsync<MiadiGecmisUrunHatasi>(() => servis.KarekodlaGirisYapAsync(Karekod("261218"), 40m));
    }

    [Fact]
    public async Task F38_Ayni_Karekod_Gece_Yarisindan_Once_Kabul_Edilir()
    {
        var gecenGeceOncesi = new DateTime(2026, 12, 18, 20, 30, 0, DateTimeKind.Utc);
        var (servis, _, stok, _) = StokKur(gecenGeceOncesi);

        await servis.KarekodlaGirisYapAsync(Karekod("261218"), 40m);

        Assert.Single(stok.Partiler);
    }

    [Fact]
    public async Task F38_Satis_Odeme_Ve_Stok_Hareketi_Zamanlari_Utc_Olur()
    {
        var saat = new SabitSaat(Simdi);
        var urunler = new SahteUrunRepository();
        var stok = new SahteStokRepository();
        var urun = new IlacDisiUrun("Deneme Ürünü", new Barkod("8699504010015"), 100m, 20, 0, UrunKategorisi.Diger);
        urunler.Urunler.Add(urun);
        stok.Partiler.Add(new StokPartisi(urun.Id, "L1", new DateOnly(2027, 12, 31), 5, 50m, Simdi));
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        var cozucu = new KarekodCozucu();
        var ayarlar = new SimulatorAyarlari { YanitGecikmesi = TimeSpan.Zero };
        var servis = new SatisServisi(
            new SahteSatisRepository(),
            urunler,
            stok,
            new SahteKarekodKutuRepository(stok),
            new StokServisi(urunler, stok, cozucu, saat),
            cozucu,
            new PosSimulatoru(ayarlar, saat),
            new OturumYetkiDenetleyicisi(oturum),
            oturum,
            saat,
            new SahteDenetimKaydedici());
        var satis = await servis.YeniSatisBaslatAsync();
        await servis.UrunEkleAsync(satis.Id, urun.Id, 1);

        await servis.OdemeAlAsync(satis.Id, OdemeTipi.Nakit, satis.Toplam);

        Assert.Equal(DateTimeKind.Utc, satis.Tarih.Kind);
        Assert.Equal(DateTimeKind.Utc, satis.KapanisTarihi!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, Assert.Single(satis.Odemeler).Tarih.Kind);
        Assert.Equal(DateTimeKind.Utc, Assert.Single(stok.Hareketler).Tarih.Kind);
    }

    [Fact]
    public async Task F38_Satis_Numarasi_Turkiye_Gunune_Gore_Verilir()
    {
        var saat = new SabitSaat(new DateTime(2026, 12, 18, 22, 0, 0, DateTimeKind.Utc));
        var urunler = new SahteUrunRepository();
        var stok = new SahteStokRepository();
        var oturum = KimlikYardimcisi.OturumAc(Rol.Kalfa);
        var cozucu = new KarekodCozucu();
        var servis = new SatisServisi(
            new SahteSatisRepository(),
            urunler,
            stok,
            new SahteKarekodKutuRepository(stok),
            new StokServisi(urunler, stok, cozucu, saat),
            cozucu,
            new PosSimulatoru(new SimulatorAyarlari(), saat),
            new OturumYetkiDenetleyicisi(oturum),
            oturum,
            saat,
            new SahteDenetimKaydedici());

        var satis = await servis.YeniSatisBaslatAsync();

        Assert.StartsWith("S261219-", satis.SatisNo);
    }
}
