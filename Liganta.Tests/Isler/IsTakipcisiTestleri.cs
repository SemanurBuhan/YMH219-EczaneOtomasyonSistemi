using Liganta.Core.Isler;

namespace Liganta.Tests.Isler;

public class IsTakipcisiTestleri
{
    private static readonly TimeSpan Bekleme = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task Kapatilinca_Bekleyen_Is_Iptal_Edilir_Ve_Bitmesi_Beklenir()
    {
        var takipci = new IsTakipcisi();
        var basladi = new TaskCompletionSource();
        var temizlikBitti = false;
        _ = takipci.Baslat(async iptal =>
        {
            try
            {
                basladi.SetResult();
                await Task.Delay(Timeout.Infinite, iptal);
            }
            finally
            {
                await Task.Delay(50, CancellationToken.None);
                temizlikBitti = true;
            }
        });
        await basladi.Task.WaitAsync(Bekleme);

        await takipci.KapatAsync().WaitAsync(Bekleme);

        Assert.True(temizlikBitti);
        Assert.True(takipci.Iptal.IsCancellationRequested);
        Assert.Equal(0, takipci.CalisanIsSayisi);
    }

    [Fact]
    public async Task Kapandiktan_Sonra_Baslatilan_Is_Hic_Calismaz()
    {
        var takipci = new IsTakipcisi();
        await takipci.KapatAsync();
        var calisti = false;

        await takipci.Baslat(_ =>
        {
            calisti = true;
            return Task.CompletedTask;
        });

        Assert.False(calisti);
    }

    [Fact]
    public async Task Ayni_Anahtarla_Ikinci_Baslatma_Ilki_Bitene_Kadar_Yok_Sayilir()
    {
        var takipci = new IsTakipcisi();
        var serbest = new TaskCompletionSource();
        var calismaSayisi = 0;
        Task Kaydet(CancellationToken _)
        {
            calismaSayisi++;
            return serbest.Task;
        }

        var ilk = takipci.Baslat(Kaydet, "kaydet");
        var ikinci = takipci.Baslat(Kaydet, "kaydet");

        Assert.True(ikinci.IsCompleted);
        Assert.True(takipci.CalisiyorMu("kaydet"));
        serbest.SetResult();
        await ilk.WaitAsync(Bekleme);
        Assert.False(takipci.CalisiyorMu("kaydet"));
        await takipci.Baslat(Kaydet, "kaydet").WaitAsync(Bekleme);
        Assert.Equal(2, calismaSayisi);
    }

    [Fact]
    public async Task Isteki_Hata_Olaya_Iletilir_Ve_Gorev_Hatali_Bitmez()
    {
        var takipci = new IsTakipcisi();
        IsHatasiBilgisi? yakalanan = null;
        takipci.HataOlustu += (_, bilgi) => yakalanan = bilgi;

        var gorev = takipci.Baslat(_ => throw new InvalidOperationException("veritabanı yok"));
        await gorev.WaitAsync(Bekleme);

        Assert.Equal(TaskStatus.RanToCompletion, gorev.Status);
        Assert.NotNull(yakalanan);
        Assert.IsType<InvalidOperationException>(yakalanan!.Hata);
        Assert.Equal("veritabanı yok", yakalanan.Hata.Message);
        Assert.False(yakalanan.IptalSirasinda);
    }

    [Fact]
    public async Task Iptal_Sonrasi_Gelen_Hata_Iptal_Sirasinda_Diye_Isaretlenir()
    {
        var takipci = new IsTakipcisi();
        var bilgiler = new List<IsHatasiBilgisi>();
        takipci.HataOlustu += (_, bilgi) => bilgiler.Add(bilgi);
        var basladi = new TaskCompletionSource();
        _ = takipci.Baslat(async iptal =>
        {
            basladi.SetResult();
            try
            {
                await Task.Delay(Timeout.Infinite, iptal);
            }
            catch (OperationCanceledException)
            {
                throw new IOException("bağlantı iptal edildi");
            }
        });
        await basladi.Task.WaitAsync(Bekleme);

        await takipci.KapatAsync().WaitAsync(Bekleme);

        var bilgi = Assert.Single(bilgiler);
        Assert.True(bilgi.IptalSirasinda);
        Assert.IsType<IOException>(bilgi.Hata);
    }

    [Fact]
    public async Task Iptal_Edilen_Is_Hata_Olarak_Bildirilmez()
    {
        var takipci = new IsTakipcisi();
        var bildirimSayisi = 0;
        takipci.HataOlustu += (_, _) => bildirimSayisi++;
        var basladi = new TaskCompletionSource();
        _ = takipci.Baslat(async iptal =>
        {
            basladi.SetResult();
            await Task.Delay(Timeout.Infinite, iptal);
        });
        await basladi.Task.WaitAsync(Bekleme);

        await takipci.KapatAsync().WaitAsync(Bekleme);

        Assert.Equal(0, bildirimSayisi);
    }

    [Fact]
    public async Task Dinleyicisi_Olmayan_Alt_Takipcinin_Hatasi_Uste_Iletilir()
    {
        var ust = new IsTakipcisi();
        IsHatasiBilgisi? yakalanan = null;
        ust.HataOlustu += (_, bilgi) => yakalanan = bilgi;
        var alt = ust.AltTakipciOlustur();

        await alt.Baslat(_ => throw new FormatException("bozuk")).WaitAsync(Bekleme);

        Assert.IsType<FormatException>(yakalanan?.Hata);
    }

    [Fact]
    public async Task Ust_Kapaninca_Alt_Takipcinin_Isleri_De_Iptal_Edilip_Beklenir()
    {
        var ust = new IsTakipcisi();
        var alt = ust.AltTakipciOlustur();
        var basladi = new TaskCompletionSource();
        var bitti = false;
        _ = alt.Baslat(async iptal =>
        {
            try
            {
                basladi.SetResult();
                await Task.Delay(Timeout.Infinite, iptal);
            }
            finally
            {
                bitti = true;
            }
        });
        await basladi.Task.WaitAsync(Bekleme);

        await ust.KapatAsync().WaitAsync(Bekleme);

        Assert.True(bitti);
        Assert.True(alt.Iptal.IsCancellationRequested);
    }

    [Fact]
    public async Task Alt_Takipci_Kapaninca_Ust_Calismaya_Devam_Eder()
    {
        var ust = new IsTakipcisi();
        var alt = ust.AltTakipciOlustur();

        await alt.KapatAsync().WaitAsync(Bekleme);
        var calisti = false;
        await ust.Baslat(_ =>
        {
            calisti = true;
            return Task.CompletedTask;
        });

        Assert.True(calisti);
        Assert.False(ust.Iptal.IsCancellationRequested);
    }

    [Fact]
    public async Task Kapanis_Isleri_Butun_Isler_Bittikten_Sonra_Sirayla_Calisir()
    {
        var takipci = new IsTakipcisi();
        var sira = new List<string>();
        var basladi = new TaskCompletionSource();
        _ = takipci.Baslat(async iptal =>
        {
            try
            {
                basladi.SetResult();
                await Task.Delay(Timeout.Infinite, iptal);
            }
            finally
            {
                sira.Add("iş");
            }
        });
        takipci.KapanisIsiEkle(() =>
        {
            sira.Add("kapanış 1");
            return Task.CompletedTask;
        });
        takipci.KapanisIsiEkle(() =>
        {
            sira.Add("kapanış 2");
            return Task.CompletedTask;
        });
        await basladi.Task.WaitAsync(Bekleme);

        await takipci.KapatAsync().WaitAsync(Bekleme);

        Assert.Equal(["iş", "kapanış 1", "kapanış 2"], sira);
    }

    [Fact]
    public async Task Hatali_Kapanis_Isi_Digerlerini_Durdurmaz_Ve_Bildirilir()
    {
        var takipci = new IsTakipcisi();
        var hatalar = new List<IsHatasiBilgisi>();
        takipci.HataOlustu += (_, bilgi) => hatalar.Add(bilgi);
        var ikinciCalisti = false;
        takipci.KapanisIsiEkle(() => throw new InvalidOperationException("kapanmadı"));
        takipci.KapanisIsiEkle(() =>
        {
            ikinciCalisti = true;
            return Task.CompletedTask;
        });

        await takipci.KapatAsync().WaitAsync(Bekleme);

        Assert.True(ikinciCalisti);
        Assert.IsType<InvalidOperationException>(Assert.Single(hatalar).Hata);
    }

    [Fact]
    public async Task Iki_Kez_Kapatmak_Ayni_Kapanisi_Bekler()
    {
        var takipci = new IsTakipcisi();
        var kapanisSayisi = 0;
        takipci.KapanisIsiEkle(() =>
        {
            kapanisSayisi++;
            return Task.CompletedTask;
        });

        await Task.WhenAll(takipci.KapatAsync(), takipci.KapatAsync()).WaitAsync(Bekleme);
        await takipci.DisposeAsync();

        Assert.Equal(1, kapanisSayisi);
    }

    [Fact]
    public async Task Yuz_Is_Ayni_Anda_Baslatilip_Kapatilinca_Hepsi_Beklenir()
    {
        var takipci = new IsTakipcisi();
        var biten = 0;
        for (var i = 0; i < 100; i++)
        {
            var gecikme = i % 7;
            _ = takipci.Baslat(async iptal =>
            {
                try
                {
                    await Task.Delay(gecikme * 3, iptal);
                    await Task.Delay(Timeout.Infinite, iptal);
                }
                finally
                {
                    Interlocked.Increment(ref biten);
                }
            });
        }

        await takipci.KapatAsync().WaitAsync(Bekleme);

        Assert.Equal(100, biten);
    }
}
