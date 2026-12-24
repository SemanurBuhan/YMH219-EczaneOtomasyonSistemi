using Liganta.Core.Arayuzler;
using Liganta.Core.Cariler;
using Liganta.Core.DisSistemler;
using Liganta.Core.Gunluk;
using Liganta.Core.Isler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;
using Liganta.UI.Ekranlar.MalKabul;
using Liganta.UI.Ekranlar.ReceteKarsilama;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Ekranlar.PerakendeSatis;

public sealed class SatisSunucusu
{
    public const int AramaSonucuEnFazla = 30;

    public const int MusteriEnFazla = 1000;

    public const string SepetBosMesaji = "Sepet boş. Önce ürünün barkodunu ya da karekodunu okutun ya da adını yazıp Enter'a basın.";

    private readonly ISatisGorunumu _gorunum;
    private readonly IServiceScopeFactory _kapsamlar;
    private readonly IKarekodCozucu _karekod;
    private readonly IsTakipcisi _isler;
    private readonly SemaphoreSlim _sira = new(1, 1);
    private Guid? _satisId;
    private Guid? _hastaId;
    private CancellationTokenSource? _odemeIptali;
    private decimal _kalan;

    public SatisSunucusu(ISatisGorunumu gorunum, IServiceScopeFactory kapsamlar, IKarekodCozucu karekod, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(kapsamlar);
        ArgumentNullException.ThrowIfNull(karekod);
        ArgumentNullException.ThrowIfNull(isler);
        _gorunum = gorunum;
        _kapsamlar = kapsamlar;
        _karekod = karekod;
        _isler = isler;
    }

    public Guid? SatisId => _satisId;

    public bool KartBekleniyorMu => _odemeIptali is not null;

    public static decimal ParaUstu(decimal? alinan, decimal kalan) => alinan is { } deger ? Satis.ParaUstu(deger, kalan) : 0;

    public static decimal OdenecekTutar(decimal? istenen, decimal kalan) => Math.Min(istenen ?? kalan, kalan);

    public void Baslat(Guid? acilacakSatis = null) =>
        _isler.Baslat(iptal => BaslatAsync(acilacakSatis, iptal), "satis-baslat");

    public void Okut(string? metin)
    {
        var temiz = MalKabulSunucusu.KarekodMetniniHazirla(metin);
        _gorunum.OkutmayiTemizle();
        if (temiz.Length == 0)
        {
            return;
        }
        _isler.Baslat(iptal => IslemAsync(sp => OkutAsync(sp, temiz, iptal), iptal));
    }

    public void DemoKutuOkut() =>
        _isler.Baslat(iptal => IslemAsync(async sp =>
        {
            var karekod = await sp.GetRequiredService<IDemoKarekodServisi>().SatisIcinOnerAsync(iptal);
            if (karekod is null)
            {
                _gorunum.MesajGoster("Stokta reçetesiz satılabilecek karekodlu kutu yok. Önce mal kabul yapın ya da stok dosyası yükleyin.", DurumRengi.Bilgi);
                return;
            }
            await OkutAsync(sp, karekod, iptal);
        }, iptal), "demo-kutu");

    public void MusteriSec() =>
        _isler.Baslat(iptal => IslemAsync(async sp =>
        {
            _gorunum.MesajiTemizle();
            await MusteriSecAsync(sp, iptal);
        }, iptal), "musteri");

    public void MusteriyiKaldir() =>
        _isler.Baslat(iptal => IslemAsync(async sp =>
        {
            _gorunum.MesajiTemizle();
            await MusteriAtaAsync(sp, null, iptal);
        }, iptal), "musteri");

    public void MiktarDegistir(Guid kalemId, int miktar) =>
        _isler.Baslat(iptal => IslemAsync(async sp =>
        {
            if (_satisId is { } id)
            {
                await sp.GetRequiredService<ISatisServisi>().KalemMiktariDegistirAsync(id, kalemId, miktar, iptal);
            }
        }, iptal));

    public void KalemCikar(Guid kalemId) =>
        _isler.Baslat(iptal => IslemAsync(async sp =>
        {
            if (_satisId is { } id)
            {
                await sp.GetRequiredService<ISatisServisi>().KalemCikarAsync(id, kalemId, iptal);
            }
        }, iptal));

    public void SatisAc(Guid satisId) =>
        _isler.Baslat(iptal => IslemAsync(_ =>
        {
            _satisId = satisId;
            _hastaId = null;
            return Task.CompletedTask;
        }, iptal));

    public void Beklet() =>
        _isler.Baslat(iptal => IslemAsync(_ => BekletAsync(), iptal));

    public void SatisiIptalEt() =>
        _isler.Baslat(iptal => IslemAsync(sp => IptalEtAsync(sp, iptal), iptal), "satis-iptal");

    public void OdemeAl(OdemeTipi tip, decimal? tutar) =>
        _isler.Baslat(iptal => IslemAsync(sp => OdemeAlAsync(sp, tip, tutar, iptal), iptal), "odeme");

    public void OdemedenVazgec() => _odemeIptali?.Cancel();

    public void TutarDegisti(decimal? alinan) => _gorunum.ParaUstunuGoster(ParaUstu(alinan, _kalan));

    public static (string Mesaj, DurumRengi Renk)? HataMesaji(Exception hata)
    {
        ArgumentNullException.ThrowIfNull(hata);
        return hata switch
        {
            OperationCanceledException => null,
            KutuBaskaSatistaHatasi => (hata.Message, DurumRengi.Uyari),
            _ when BilinenHataMi(hata) => (hata.Message, DurumRengi.Risk),
            _ => (KullaniciHataMesaji.Olustur(hata, HataYoneticisi.GunlukKlasoru), DurumRengi.Risk)
        };
    }

    private static bool BilinenHataMi(Exception hata) =>
        hata is SatisHatasi or CariHatasi or StokHatasi or YetkisizIslemHatasi or OturumGecersizHatasi or PosBaglantiHatasi;

    private async Task BaslatAsync(Guid? acilacakSatis, CancellationToken iptal)
    {
        await IslemAsync(async sp =>
        {
            if (acilacakSatis is { } id)
            {
                _satisId = id;
                return;
            }
            var liste = await sp.GetRequiredService<IYarimSatisServisi>().YarimKalanSatislariGetirAsync(iptal);
            if (liste.Count == 0)
            {
                return;
            }
            switch (_gorunum.YarimSatisSor(liste))
            {
                case YarimSatisKarari.SatisaDon:
                    _satisId = liste.OrderByDescending(s => s.SonIslemZamani).First().SatisId;
                    break;
                case YarimSatisKarari.IptalEt:
                    var sonuc = await YarimSatisUyarisi.IptalEtAsync(sp, liste, iptal);
                    _gorunum.MesajGoster(sonuc.Mesaj(), sonuc.KartliKalan > 0 || sonuc.Hatali > 0 ? DurumRengi.Uyari : DurumRengi.Uygun);
                    break;
            }
        }, iptal);
    }

    private async Task IslemAsync(Func<IServiceProvider, Task> islem, CancellationToken iptal)
    {
        await _sira.WaitAsync(iptal);
        try
        {
            await using var kapsam = _kapsamlar.CreateAsyncScope();
            var sp = kapsam.ServiceProvider;
            try
            {
                await islem(sp);
            }
            catch (Exception hata) when (hata is not OperationCanceledException || !iptal.IsCancellationRequested)
            {
                HatayiGoster(hata);
            }
            try
            {
                await SepetiYenileAsync(sp, iptal);
            }
            catch (Exception hata) when (hata is not OperationCanceledException || !iptal.IsCancellationRequested)
            {
                HatayiGoster(hata);
            }
        }
        finally
        {
            _sira.Release();
        }
    }

    private void HatayiGoster(Exception hata)
    {
        if (HataMesaji(hata) is not { } mesaj)
        {
            return;
        }
        if (!BilinenHataMi(hata))
        {
            HataYoneticisi.Gunluge("Perakende satış", hata);
        }
        _gorunum.MesajGoster(mesaj.Mesaj, mesaj.Renk);
    }

    private async Task SepetiYenileAsync(IServiceProvider sp, CancellationToken iptal)
    {
        Satis? satis = null;
        if (_satisId is { } id)
        {
            try
            {
                satis = await sp.GetRequiredService<ISatisServisi>().GetirAsync(id, iptal);
            }
            catch (SatisHatasi)
            {
                satis = null;
            }
            if (satis is not { AcikMi: true })
            {
                satis = null;
                _satisId = null;
                _hastaId = null;
            }
        }
        var sepet = satis is null ? SepetGorunumu.Bos : SepetGorunumu.Olustur(satis);
        _kalan = sepet.Kalan;
        _gorunum.SepetiGoster(sepet);
        _gorunum.MusteriyiGoster(await MusteriGorunumuAsync(sp, satis, iptal));
        var digerleri = await sp.GetRequiredService<IYarimSatisServisi>().YarimKalanSatislariGetirAsync(iptal);
        _gorunum.DigerSatislariGoster(digerleri.Where(s => s.SatisId != _satisId).ToList());
        _gorunum.OkutmayaOdaklan();
    }

    private async Task<MusteriGorunumu?> MusteriGorunumuAsync(IServiceProvider sp, Satis? satis, CancellationToken iptal)
    {
        if (satis is not null)
        {
            _hastaId = satis.HastaId;
        }
        if (_hastaId is not { } hastaId)
        {
            return null;
        }
        var hasta = await sp.GetRequiredService<IHastaServisi>().GetirAsync(hastaId, iptal);
        var durum = await sp.GetRequiredService<ICariServisi>().VeresiyeDurumuGetirAsync(hastaId, iptal);
        var metin = durum.CariHesapId is null
            ? "Veresiye hesabı yok"
            : durum.VeresiyeYazilabilir
                ? $"Borcu {Para.Metin(durum.Bakiye)}, {Para.Metin(durum.KalanLimit)} daha yazılabilir"
                : $"Borcu {Para.Metin(durum.Bakiye)}, veresiye yazılamaz";
        return new MusteriGorunumu(hasta.AdSoyad, metin, satis?.ReceteId is null);
    }

    private async Task MusteriSecAsync(IServiceProvider sp, CancellationToken iptal)
    {
        var bugun = TurkiyeSaati.Bugun(sp.GetRequiredService<TimeProvider>());
        var hastalar = await sp.GetRequiredService<IHastaServisi>().ListeGetirAsync(null, MusteriEnFazla, iptal);
        var secenekler = hastalar.Where(h => h.Aktif).Select(h => ReceteKarsilamaSunucusu.HastaSecenegiOlustur(h, bugun)).ToList();
        if (secenekler.Count == 0)
        {
            _gorunum.MesajGoster("Kayıtlı hasta yok. Önce Hastalar ekranından hasta ekleyin.", DurumRengi.Bilgi);
            return;
        }
        if (_gorunum.MusteriSec(secenekler) is { } secilen)
        {
            await MusteriAtaAsync(sp, secilen, iptal);
        }
    }

    private async Task MusteriAtaAsync(IServiceProvider sp, Guid? hastaId, CancellationToken iptal)
    {
        if (_satisId is { } id)
        {
            await sp.GetRequiredService<ISatisServisi>().HastaAtaAsync(id, hastaId, iptal);
        }
        _hastaId = hastaId;
    }

    private async Task<bool> VeresiyeHazirlaAsync(IServiceProvider sp, CancellationToken iptal)
    {
        if (_hastaId is null)
        {
            await MusteriSecAsync(sp, iptal);
        }
        if (_hastaId is not { } hastaId)
        {
            _gorunum.MesajGoster("Veresiye için önce müşteriyi seçin; borç onun hesabına yazılır.", DurumRengi.Uyari);
            return false;
        }
        var cari = sp.GetRequiredService<ICariServisi>();
        var durum = await cari.VeresiyeDurumuGetirAsync(hastaId, iptal);
        if (durum.CariHesapId is not null)
        {
            return true;
        }
        if (!sp.GetRequiredService<IYetkiDenetleyici>().YetkisiVarMi(Yetki.CariVeVeresiye))
        {
            _gorunum.MesajGoster(durum.Mesaj, DurumRengi.Uyari);
            return false;
        }
        if (!_gorunum.OnayIste($"{durum.HastaKisaAd} için veresiye hesabı yok. {Para.Metin(CariHesap.VarsayilanHastaKrediLimiti)} limitle açılsın mı?", "Hesabı aç"))
        {
            return false;
        }
        await cari.HastaHesabiAcAsync(hastaId, CariHesap.VarsayilanHastaKrediLimiti, iptal);
        return true;
    }

    private async Task<Guid> SatisHazirlaAsync(IServiceProvider sp, CancellationToken iptal)
    {
        if (_satisId is { } mevcut)
        {
            return mevcut;
        }
        var satis = await sp.GetRequiredService<ISatisServisi>().YeniSatisBaslatAsync(_hastaId, iptal);
        _satisId = satis.Id;
        return satis.Id;
    }

    private async Task OkutAsync(IServiceProvider sp, string metin, CancellationToken iptal)
    {
        _gorunum.MesajiTemizle();
        var servis = sp.GetRequiredService<ISatisServisi>();
        if (_karekod.TryCoz(metin, out _))
        {
            await servis.KarekodlaEkleAsync(await SatisHazirlaAsync(sp, iptal), metin, iptal);
            return;
        }
        var urunler = sp.GetRequiredService<IUrunRepository>();
        if (Barkod.TryOlustur(metin, out var barkod))
        {
            var urun = await urunler.BarkodlaBulAsync(barkod, iptal);
            if (urun is null)
            {
                _gorunum.MesajGoster($"{barkod.Deger} barkodlu ürün kayıtlı değil. Barkodu yeniden okutun ya da ürünün adını yazıp arayın.", DurumRengi.Uyari);
                return;
            }
            await servis.UrunEkleAsync(await SatisHazirlaAsync(sp, iptal), urun.Id, 1, iptal);
            return;
        }
        var bulunanlar = await urunler.AdaGoreAraAsync(metin, AramaSonucuEnFazla, iptal);
        var secilen = bulunanlar.Count switch
        {
            0 => null,
            1 => bulunanlar[0].Id,
            _ => _gorunum.UrunSec(bulunanlar.Select(UrunSecenegi.Olustur).ToList())
        };
        if (secilen is null)
        {
            if (bulunanlar.Count == 0)
            {
                _gorunum.MesajGoster($"\"{metin}\" adında ürün bulunamadı. Yazımı kontrol edin ya da barkodu okutun.", DurumRengi.Uyari);
            }
            return;
        }
        await servis.UrunEkleAsync(await SatisHazirlaAsync(sp, iptal), secilen.Value, 1, iptal);
    }

    private Task BekletAsync()
    {
        if (_satisId is null)
        {
            _gorunum.MesajGoster("Beklemeye alınacak satış yok. Önce ürün okutun.", DurumRengi.Bilgi);
            return Task.CompletedTask;
        }
        _satisId = null;
        _hastaId = null;
        _gorunum.MesajGoster("Satış beklemeye alındı. Yeni müşteriye geçebilirsiniz; bekleyen satışa \"Açık satışlar\" listesinden dönersiniz.", DurumRengi.Bilgi);
        return Task.CompletedTask;
    }

    private async Task IptalEtAsync(IServiceProvider sp, CancellationToken iptal)
    {
        if (_satisId is not { } id)
        {
            _gorunum.MesajGoster("İptal edilecek satış yok.", DurumRengi.Bilgi);
            return;
        }
        var servis = sp.GetRequiredService<ISatisServisi>();
        var satis = await servis.GetirAsync(id, iptal);
        if (satis.Kalemler.Count > 0 && !_gorunum.OnayIste($"{satis.SatisNo} numaralı satış ({Para.Metin(satis.Toplam)}, {satis.Kalemler.Count} satır) iptal edilsin mi? Sepet boşaltılır.", "Satışı iptal et"))
        {
            return;
        }
        await servis.IptalEtAsync(id, iptal);
        _satisId = null;
        _gorunum.MesajGoster($"{satis.SatisNo} iptal edildi. Yeni satış için ürün okutun.", DurumRengi.Bilgi);
    }

    private async Task OdemeAlAsync(IServiceProvider sp, OdemeTipi tip, decimal? tutar, CancellationToken iptal)
    {
        if (_satisId is not { } id || _kalan <= 0)
        {
            _gorunum.MesajGoster(SepetBosMesaji, DurumRengi.Uyari);
            return;
        }
        if (tutar is <= 0)
        {
            _gorunum.MesajGoster("Alınan tutar sıfırdan büyük olmalı. Tutarı yazın.", DurumRengi.Uyari);
            return;
        }
        if (tip == OdemeTipi.Veresiye && !await VeresiyeHazirlaAsync(sp, iptal))
        {
            return;
        }
        var kalan = _kalan;
        var odenecek = OdenecekTutar(tutar, kalan);
        var paraUstu = tip == OdemeTipi.Nakit ? ParaUstu(tutar, kalan) : 0;
        _gorunum.MesajiTemizle();
        var servis = sp.GetRequiredService<ISatisServisi>();
        using var vazgecme = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        if (tip == OdemeTipi.Kart)
        {
            _odemeIptali = vazgecme;
            var cihaz = sp.GetRequiredService<IPosServisi>().CihazAdi;
            _gorunum.KartBekleniyorGoster(true, $"{cihaz} cihazında {Para.Metin(odenecek)} için kart bekleniyor. Müşteri kartı okutup işlemi onaylasın.");
        }
        try
        {
            var sonuc = await servis.OdemeAlAsync(id, tip, odenecek, vazgecme.Token);
            if (!sonuc.Basarili)
            {
                _gorunum.MesajGoster(sonuc.Mesaj, sonuc.PosSonucu == PosSonucTuru.IptalEdildi ? DurumRengi.Uyari : DurumRengi.Risk);
                return;
            }
            var mesaj = sonuc.Mesaj;
            if (sonuc.SatisTamamlandi && paraUstu > 0)
            {
                mesaj += $" Para üstü: {Para.Metin(paraUstu)}.";
            }
            _gorunum.MesajGoster(mesaj, sonuc.SatisTamamlandi ? DurumRengi.Uygun : DurumRengi.Bilgi);
        }
        catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
        {
            _gorunum.MesajGoster(PosSonucu.IptalEdildi().Mesaj, DurumRengi.Uyari);
        }
        finally
        {
            _odemeIptali = null;
            _gorunum.KartBekleniyorGoster(false, null);
        }
    }
}
