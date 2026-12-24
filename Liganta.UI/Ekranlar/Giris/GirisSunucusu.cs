using Liganta.Core.Arayuzler;
using Liganta.Core.Eczane;
using Liganta.Core.Gunluk;
using Liganta.Core.Kimlik;
using Liganta.UI.Uygulama;

namespace Liganta.UI.Ekranlar.Giris;

public sealed class GirisSunucusu
{
    public const string BeklenmeyenHataMesaji = "Giriş yapılamadı, veritabanı yanıt vermedi. Birkaç saniye bekleyip yeniden deneyin; düzelmezse Liganta'yı kapatıp açın.";

    private static readonly string[] KurulumAlanlari =
    [
        EczaneBilgisi.AdAlani,
        EczaneBilgisi.IlAlani,
        EczaneBilgisi.IlceAlani,
        KullaniciAlanlari.AdSoyad,
        KullaniciAlanlari.KullaniciAdi,
        KullaniciAlanlari.Parola,
        KullaniciAlanlari.ParolaTekrar
    ];

    private readonly IGirisGorunumu _gorunum;
    private readonly IGirisServisi _girisServisi;
    private readonly IGirisEkraniServisi _ekranServisi;
    private readonly IIlkKurulumServisi _kurulumServisi;
    private readonly IAnaSayfaOzetServisi _ozetServisi;
    private readonly IOrnekVeriYukleyici _ornekVeri;
    private readonly SemaphoreSlim _veriKilidi = new(1, 1);
    private bool _mesgul;

    public GirisSunucusu(
        IGirisGorunumu gorunum,
        IGirisServisi girisServisi,
        IGirisEkraniServisi ekranServisi,
        IIlkKurulumServisi kurulumServisi,
        IAnaSayfaOzetServisi ozetServisi,
        IOrnekVeriYukleyici ornekVeri)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(girisServisi);
        ArgumentNullException.ThrowIfNull(ekranServisi);
        ArgumentNullException.ThrowIfNull(kurulumServisi);
        ArgumentNullException.ThrowIfNull(ozetServisi);
        ArgumentNullException.ThrowIfNull(ornekVeri);
        _gorunum = gorunum;
        _girisServisi = girisServisi;
        _ekranServisi = ekranServisi;
        _kurulumServisi = kurulumServisi;
        _ozetServisi = ozetServisi;
        _ornekVeri = ornekVeri;
    }

    public async Task YukleAsync(CancellationToken iptal = default)
    {
        try
        {
            await _veriKilidi.WaitAsync(iptal);
            try
            {
                await EkraniYukleAsync(iptal);
            }
            finally
            {
                _veriKilidi.Release();
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            _gorunum.HataGoster(BeklenmeyenHataMesaji);
        }
    }

    private async Task EkraniYukleAsync(CancellationToken iptal)
    {
        var bilgi = await _ekranServisi.BilgiGetirAsync(iptal);
        _gorunum.EczaneGoster(bilgi.EczaneMetni);
        if (bilgi.KurulumGerekli)
        {
            SecimeDon();
            return;
        }
        _gorunum.KutucuklariGoster(bilgi.Kutucuklar);
        var ozet = await _ozetServisi.OzetGetirAsync(iptal);
        _gorunum.SolPaneliGoster($"{ozet.Selam}.", ozet.IsSayisiMetni, ozet.Isler.Select(i => i.Baslik).ToList());
    }

    public void SecimeDon()
    {
        if (_mesgul)
        {
            return;
        }
        _gorunum.SolPaneliGoster("Hoş geldiniz.", "Liganta kullanıma hazır.", ["Kendi eczanenizi kurabilir ya da örnek verilerle deneyebilirsiniz."]);
        _gorunum.SecimiGoster();
    }

    public void YeniEczaneSec()
    {
        if (_mesgul)
        {
            return;
        }
        _gorunum.SolPaneliGoster("Hoş geldiniz.", "Eczanenizi kuralım.",
        [
            "Eczane bilgilerinizi ve eczacı hesabınızı yazın.",
            "Stoğunuzu, çalışanlarınızı ve kasayı sonraki adımda hazırlarsınız."
        ]);
        _gorunum.KurulumuGoster();
    }

    public async Task OrnekVerileriYukleAsync(CancellationToken iptal = default)
    {
        if (_mesgul)
        {
            return;
        }
        _mesgul = true;
        _gorunum.OrnekVeriDurumuGoster("Örnek veriler hazırlanıyor, yaklaşık 15 saniye sürer.", true, false);
        var ilerleme = new Progress<string>(metin =>
        {
            if (_mesgul)
            {
                _gorunum.OrnekVeriDurumuGoster($"{metin}…", true, false);
            }
        });
        try
        {
            await KilitliAsync(async () =>
            {
                await _ornekVeri.YukleAsync(iptal, ilerleme);
                _gorunum.GirisiGoster("Örnek veriler hazır. Kişi seçip giriş yapın; parolalar README'nin Demo hesapları bölümünde.");
                await EkraniYukleAsync(iptal);
                return true;
            }, iptal);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata)
        {
            HataYoneticisi.Gunluge("Örnek veri yükleme", hata);
            _gorunum.OrnekVeriDurumuGoster("Örnek veriler yüklenemedi, hiçbir kayıt eklenmedi. " + KullaniciHataMesaji.Olustur(hata, HataYoneticisi.GunlukKlasoru), false, true);
        }
        finally
        {
            _mesgul = false;
        }
    }

    public async Task<bool> GirisYapAsync(string? kullaniciAdi, string? parola, CancellationToken iptal = default)
    {
        if (_mesgul)
        {
            return false;
        }
        _mesgul = true;
        _gorunum.HatayiTemizle();
        _gorunum.MesgulGoster(true);
        try
        {
            var sonuc = await KilitliAsync(() => _girisServisi.GirisYapAsync(kullaniciAdi ?? string.Empty, parola ?? string.Empty, iptal), iptal);
            if (sonuc.Basarili)
            {
                return true;
            }
            _gorunum.HataGoster(sonuc.HataMesaji ?? BeklenmeyenHataMesaji);
            OdagiBelirle(kullaniciAdi);
            return false;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception)
        {
            _gorunum.HataGoster(BeklenmeyenHataMesaji);
            OdagiBelirle(kullaniciAdi);
            return false;
        }
        finally
        {
            _mesgul = false;
            _gorunum.MesgulGoster(false);
        }
    }

    public async Task<bool> KurAsync(IlkKurulumBilgisi bilgi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(bilgi);
        if (_mesgul)
        {
            return false;
        }
        _mesgul = true;
        _gorunum.KurulumHatalariniTemizle();
        _gorunum.KurulumMesgulGoster(true);
        try
        {
            var sonuc = await KilitliAsync(() => _kurulumServisi.KurAsync(bilgi, iptal), iptal);
            if (sonuc.Basarili)
            {
                return true;
            }
            var gosterilen = false;
            foreach (var alan in KurulumAlanlari)
            {
                if (sonuc.Hatalar.IlkHata(alan) is { } mesaj)
                {
                    _gorunum.KurulumHatasiGoster(alan, mesaj);
                    gosterilen = true;
                }
            }
            if (!gosterilen)
            {
                _gorunum.KurulumHatasiGoster(Core.Dogrulama.DogrulamaSonucu.GenelAlan, sonuc.Mesaj);
            }
            return false;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception)
        {
            _gorunum.KurulumHatasiGoster(Core.Dogrulama.DogrulamaSonucu.GenelAlan, BeklenmeyenHataMesaji);
            return false;
        }
        finally
        {
            _mesgul = false;
            _gorunum.KurulumMesgulGoster(false);
        }
    }

    private void OdagiBelirle(string? kullaniciAdi)
    {
        _gorunum.ParolayiTemizle();
        if (string.IsNullOrWhiteSpace(kullaniciAdi))
        {
            _gorunum.KullaniciAdinaOdaklan();
        }
        else
        {
            _gorunum.ParolayaOdaklan();
        }
    }

    private async Task<T> KilitliAsync<T>(Func<Task<T>> islem, CancellationToken iptal)
    {
        await _veriKilidi.WaitAsync(iptal);
        try
        {
            return await islem();
        }
        finally
        {
            _veriKilidi.Release();
        }
    }
}
