using System.Diagnostics;
using Liganta.Core.Arayuzler;
using Liganta.Core.Karekod;
using Liganta.Core.MalKabul;
using Liganta.Core.Stok;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.MalKabul;

public class MalKabulOturumuTestleri
{
    private const string GS = "\u001D";
    private const string Gtin14 = "08699504010015";
    private const string Barkod13 = "8699504010015";
    private static readonly DateTime Simdi = new(2026, 12, 17, 10, 0, 0);

    private sealed class YavasStokServisi : IStokServisi
    {
        private readonly int _bekleme;
        private int _cagriSayisi;
        public List<string> Cagrilanlar { get; } = [];
        public HashSet<string> HataVerilecekler { get; } = [];
        public int CagriSayisi => _cagriSayisi;

        public YavasStokServisi(int beklemeMs) => _bekleme = beklemeMs;

        public async Task<StokGirisSonucu> KarekodlaGirisYapAsync(string hamKarekod, decimal alisFiyati, CancellationToken iptal = default)
        {
            Interlocked.Increment(ref _cagriSayisi);
            lock (Cagrilanlar)
            {
                Cagrilanlar.Add(hamKarekod);
            }
            await Task.Delay(_bekleme, iptal);
            if (HataVerilecekler.Contains(hamKarekod))
            {
                throw new UrunBulunamadiHatasi("08699504010015");
            }
            return new StokGirisSonucu(Guid.NewGuid(), "Deneme", Guid.NewGuid(), Guid.NewGuid(), "LOT1", new DateOnly(2027, 12, 31), false, 1);
        }

        public Task<IReadOnlyList<StokDusumu>> StokDusAsync(Guid urunId, int adet, string? aciklama = null, CancellationToken iptal = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<MiadiYaklasanParti>> MiadiYaklasanlarAsync(int gun, CancellationToken iptal = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<KritikStokBilgisi>> KritikStoktakilerAsync(CancellationToken iptal = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<KritikStokBilgisi>> TukenenlerAsync(CancellationToken iptal = default)
            => throw new NotSupportedException();
    }

    private static string Karekod(string seri, string gtin = Gtin14, string parti = "LOT1")
        => $"01{gtin}17271231" + $"10{parti}{GS}21{seri}";

    private static MalKabulOturumu OturumKur(IStokServisi servis)
        => new(servis, new KarekodCozucu(), new SabitSaat(Simdi));

    [Fact]
    public async Task E12_Okut_Servis_Yavas_Olsa_Da_Aninda_Doner_Ve_Satirlar_Listeye_Duser()
    {
        var servis = new YavasStokServisi(30);
        await using var oturum = OturumKur(servis);

        var olcum = Stopwatch.StartNew();
        for (var i = 1; i <= 200; i++)
        {
            oturum.Okut(Karekod($"SN{i}"), 10m);
        }
        olcum.Stop();

        Assert.True(olcum.ElapsedMilliseconds < 2000, $"200 okutma {olcum.ElapsedMilliseconds} ms sürdü.");
        Assert.Equal(200, oturum.Satirlar.Count);
        Assert.Equal(200, oturum.Ozet.OkutulanSayisi);
        await oturum.TumuIsleninceyeKadarBekleAsync();
    }

    [Fact]
    public async Task E12_Satirlar_Okutma_Sirasiyla_Bekliyor_Olarak_Gorunur()
    {
        var servis = new YavasStokServisi(200);
        await using var oturum = OturumKur(servis);

        var ilk = oturum.Okut(Karekod("SN1"), 10m);
        var ikinci = oturum.Okut(Karekod("SN2"), 10m);
        var ucuncu = oturum.Okut(Karekod("SN3"), 10m);

        Assert.Equal([1, 2, 3], new[] { ilk.SiraNo, ikinci.SiraNo, ucuncu.SiraNo });
        Assert.All(new[] { ilk, ikinci, ucuncu }, s => Assert.True(s.BekliyorMu));
        Assert.Equal(["SN1", "SN2", "SN3"], oturum.Satirlar.Select(s => s.SeriNo!).ToArray());
        Assert.Equal("Bekliyor", ilk.DurumAdi);
        await oturum.TumuIsleninceyeKadarBekleAsync();
    }

    [Fact]
    public async Task E12_Hepsi_Sonunda_Islenir_Ve_Olay_Her_Satir_Icin_Gelir()
    {
        var servis = new YavasStokServisi(20);
        await using var oturum = OturumKur(servis);
        var olaylar = new List<MalKabulSatiriOlayBilgisi>();
        oturum.SatirArkaPlandaGuncellendi += (_, bilgi) =>
        {
            lock (olaylar)
            {
                olaylar.Add(bilgi);
            }
        };

        for (var i = 1; i <= 10; i++)
        {
            oturum.Okut(Karekod($"SN{i}"), 10m);
        }
        await oturum.TumuIsleninceyeKadarBekleAsync().WaitAsync(TimeSpan.FromSeconds(30));

        Assert.All(oturum.Satirlar, s => Assert.True(s.KabulEdildiMi));
        Assert.Equal(10, olaylar.Count);
        Assert.True(olaylar[^1].Ozet.TumuIslendiMi);
        Assert.Equal(10, oturum.Ozet.KabulSayisi);
    }

    [Fact]
    public async Task E12_Ayni_Kutu_Ikinci_Kez_Okutulursa_Aninda_Hata_Olur_Ve_Servis_Cagrilmaz()
    {
        var servis = new YavasStokServisi(20);
        await using var oturum = OturumKur(servis);

        oturum.Okut(Karekod("SN1"), 10m);
        var tekrar = oturum.Okut(Karekod("SN1"), 10m);

        Assert.True(tekrar.HataliMi);
        Assert.Contains(MalKabulOturumu.TekrarOkutmaMesaji, tekrar.HataMesaji);
        await oturum.TumuIsleninceyeKadarBekleAsync();
        Assert.Equal(1, servis.CagriSayisi);
        Assert.Equal(2, oturum.Ozet.OkutulanSayisi);
        Assert.Equal(1, oturum.Ozet.KabulSayisi);
        Assert.Equal(1, oturum.Ozet.HataSayisi);
    }

    [Fact]
    public async Task E12_Gecersiz_Karekod_Aninda_Hata_Satiri_Olur_Ve_Servis_Cagrilmaz()
    {
        var servis = new YavasStokServisi(10);
        await using var oturum = OturumKur(servis);

        var satir = oturum.Okut("bozuk karekod", 10m);

        Assert.True(satir.HataliMi);
        Assert.False(string.IsNullOrWhiteSpace(satir.HataMesaji));
        Assert.Equal(0, servis.CagriSayisi);
        Assert.True(oturum.Ozet.TumuIslendiMi);
    }

    [Fact]
    public async Task E12_Bir_Kutunun_Hatasi_Iscinin_Digerlerini_Islemesini_Durdurmaz()
    {
        var servis = new YavasStokServisi(10);
        var kotu = Karekod("SN2");
        servis.HataVerilecekler.Add(kotu);
        await using var oturum = OturumKur(servis);

        oturum.Okut(Karekod("SN1"), 10m);
        oturum.Okut(kotu, 10m);
        oturum.Okut(Karekod("SN3"), 10m);
        await oturum.TumuIsleninceyeKadarBekleAsync().WaitAsync(TimeSpan.FromSeconds(30));

        Assert.True(oturum.Satirlar[0].KabulEdildiMi);
        Assert.True(oturum.Satirlar[1].HataliMi);
        Assert.True(oturum.Satirlar[2].KabulEdildiMi);
        Assert.Equal(new MalKabulOzeti(3, 2, 1, 0), oturum.Ozet);
    }

    [Fact]
    public async Task E12_Hatali_Kutu_Yeniden_Okutulabilir()
    {
        var servis = new YavasStokServisi(10);
        var kotu = Karekod("SN1");
        servis.HataVerilecekler.Add(kotu);
        await using var oturum = OturumKur(servis);
        oturum.Okut(kotu, 10m);
        await oturum.TumuIsleninceyeKadarBekleAsync();

        servis.HataVerilecekler.Clear();
        var yeniden = oturum.Okut(kotu, 10m);
        await oturum.TumuIsleninceyeKadarBekleAsync();

        Assert.True(yeniden.BekliyorMu);
        Assert.True(oturum.Satirlar[1].KabulEdildiMi);
    }

    [Fact]
    public async Task E12_Gercek_Stok_Servisi_Ile_100_Karekodlu_Kutu_Kabul_Edilir()
    {
        var urunler = new SahteUrunRepository();
        var stok = new SahteStokRepository();
        urunler.Urunler.Add(new IlacDisiUrun("Test Ürünü", new Barkod(Barkod13), 100m, 20, 0, UrunKategorisi.Diger));
        var cozucu = new KarekodCozucu();
        var servis = new StokServisi(urunler, stok, cozucu, new SabitSaat(Simdi));
        await using var oturum = new MalKabulOturumu(servis, cozucu, new SabitSaat(Simdi));

        for (var i = 1; i <= 100; i++)
        {
            oturum.Okut(Karekod($"SN{i}"), 40m);
        }
        await oturum.TumuIsleninceyeKadarBekleAsync().WaitAsync(TimeSpan.FromSeconds(60));

        Assert.Equal(new MalKabulOzeti(100, 100, 0, 0), oturum.Ozet);
        Assert.Equal(100, stok.Kutular.Count);
        var parti = Assert.Single(stok.Partiler);
        Assert.Equal(100, parti.Miktar);
        Assert.Equal(100, stok.Hareketler.Count);
    }

    [Fact]
    public async Task E12_Ozet_Sayilari_Kabul_Hata_Ve_Bekleyeni_Dogru_Verir()
    {
        var servis = new YavasStokServisi(300);
        await using var oturum = OturumKur(servis);

        oturum.Okut(Karekod("SN1"), 10m);
        oturum.Okut("bozuk", 10m);
        oturum.Okut(Karekod("SN1"), 10m);

        var ara = oturum.Ozet;
        Assert.Equal(3, ara.OkutulanSayisi);
        Assert.Equal(2, ara.HataSayisi);
        Assert.Equal(1, ara.BekleyenSayisi);
        Assert.False(ara.TumuIslendiMi);

        await oturum.TumuIsleninceyeKadarBekleAsync();
        Assert.Equal(new MalKabulOzeti(3, 1, 2, 0), oturum.Ozet);
    }

    [Fact]
    public async Task E12_DisposeAsync_Bekleyenleri_Isler()
    {
        var servis = new YavasStokServisi(20);
        var oturum = OturumKur(servis);
        for (var i = 1; i <= 5; i++)
        {
            oturum.Okut(Karekod($"SN{i}"), 10m);
        }

        await oturum.DisposeAsync();

        Assert.Equal(5, servis.CagriSayisi);
        Assert.Equal(new MalKabulOzeti(5, 5, 0, 0), oturum.Ozet);
    }

    [Fact]
    public async Task E12_Kapanmis_Oturuma_Okutma_Reddedilir()
    {
        var oturum = OturumKur(new YavasStokServisi(1));
        await oturum.DisposeAsync();

        Assert.Throws<ObjectDisposedException>(() => oturum.Okut(Karekod("SN1"), 10m));
    }

    [Fact]
    public async Task E12_Negatif_Alis_Fiyati_Reddedilir()
    {
        await using var oturum = OturumKur(new YavasStokServisi(1));

        Assert.Throws<ArgumentOutOfRangeException>(() => oturum.Okut(Karekod("SN1"), -1m));
    }

    [Fact]
    public async Task E12_Bekleyen_Yokken_Bekleme_Hemen_Tamamlanir()
    {
        await using var oturum = OturumKur(new YavasStokServisi(1));

        await oturum.TumuIsleninceyeKadarBekleAsync().WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(MalKabulOzeti.Bos, oturum.Ozet);
    }
}
