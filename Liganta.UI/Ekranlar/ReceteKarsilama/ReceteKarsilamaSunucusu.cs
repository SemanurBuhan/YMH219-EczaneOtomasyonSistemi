using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler;
using Liganta.Core.Gunluk;
using Liganta.Core.Hastalar;
using Liganta.Core.Isler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Receteler;
using Liganta.Core.Satislar;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Sut;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;
using Liganta.UI.Ekranlar.MalKabul;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Ekranlar.ReceteKarsilama;

public sealed class ReceteKarsilamaSunucusu
{
    public const string BaslangicMesaji = "E-reçete numarasını yazıp Enter'a basın. Reçete açılınca kutuların karekodunu aynı kutuya okutun.";

    private readonly IReceteKarsilamaGorunumu _gorunum;
    private readonly IServiceScopeFactory _kapsamlar;
    private readonly IKarekodCozucu _karekod;
    private readonly TimeProvider _saat;
    private readonly IsTakipcisi _isler;
    private readonly SemaphoreSlim _sira = new(1, 1);
    private readonly HashSet<Guid> _secilmeyenler = [];
    private Guid? _receteId;
    private Guid? _satisId;
    private IReadOnlyList<string> _digerler = [];
    private CancellationTokenSource? _odemeIptali;
    private ReceteKontrolSonucu? _kontrol;
    private Guid? _kontrolEdilen;
    private CancellationTokenSource? _kontrolIptali;

    public ReceteKarsilamaSunucusu(IReceteKarsilamaGorunumu gorunum, IServiceScopeFactory kapsamlar, IKarekodCozucu karekod, TimeProvider saat, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(kapsamlar);
        ArgumentNullException.ThrowIfNull(karekod);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(isler);
        _gorunum = gorunum;
        _kapsamlar = kapsamlar;
        _karekod = karekod;
        _saat = saat;
        _isler = isler;
    }

    public Guid? ReceteId => _receteId;

    public bool OdemeBekleniyorMu => _odemeIptali is not null;

    public static (string Mesaj, DurumRengi Renk)? HataMesaji(Exception hata)
    {
        ArgumentNullException.ThrowIfNull(hata);
        return hata switch
        {
            OperationCanceledException => null,
            KarekodTekrarHatasi => (hata.Message, DurumRengi.Uyari),
            _ when BilinenHataMi(hata) => (hata.Message, DurumRengi.Risk),
            _ => (KullaniciHataMesaji.Olustur(hata, HataYoneticisi.GunlukKlasoru), DurumRengi.Risk)
        };
    }

    private static bool BilinenHataMi(Exception hata) =>
        hata is ReceteHatasi or SatisHatasi or StokHatasi or YetkisizIslemHatasi or OturumGecersizHatasi or PosBaglantiHatasi or MedulaBaglantiHatasi or ArgumentException;

    public const string HastaGetiriliyorMetni = "Hasta bilgileri getiriliyor…";

    public void Baslat()
    {
        _gorunum.MesajGoster(BaslangicMesaji, DurumRengi.Bilgi);
        _isler.Baslat(iptal => IslemAsync(_ => Task.CompletedTask, iptal), "recete-baslat");
    }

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

    public void ReceteAc(string eReceteNo) =>
        _isler.Baslat(iptal => IslemAsync(sp => SorgulaAsync(sp, eReceteNo, iptal), iptal));

    public void DemoKutuOkut() =>
        _isler.Baslat(iptal => IslemAsync(sp => DemoKutuOkutAsync(sp, iptal), iptal));

    public void SonKutuyuCikar(Guid kalemId) =>
        _isler.Baslat(iptal => IslemAsync(sp => SonKutuyuCikarAsync(sp, kalemId, iptal), iptal));

    public void MedulayaGonder() =>
        _isler.Baslat(iptal => IslemAsync(sp => GonderAsync(sp, iptal), iptal), "recete-gonder");

    public void SecimDegisti(Guid receteId, bool secili)
    {
        if (secili)
        {
            _secilmeyenler.Remove(receteId);
        }
        else
        {
            _secilmeyenler.Add(receteId);
        }
        _isler.Baslat(iptal => IslemAsync(_ => Task.CompletedTask, iptal));
    }

    public void OdemeAl(OdemeTipi tip) =>
        _isler.Baslat(iptal => IslemAsync(sp => OdemeAlAsync(sp, tip, iptal), iptal), "recete-odeme");

    public void OdemedenVazgec() => _odemeIptali?.Cancel();

    public void YeniRecete() =>
        _isler.Baslat(iptal => IslemAsync(sp => YeniReceteAsync(sp, iptal), iptal));

    public void YarimKalanlariAc() =>
        _isler.Baslat(iptal => IslemAsync(sp => ListedenAcAsync(sp, ReceteDurumu.Taslak, iptal), iptal));

    public void GidenKutusunuAc() =>
        _isler.Baslat(iptal => IslemAsync(sp => ListedenAcAsync(sp, ReceteDurumu.GidenKutusunda, iptal), iptal));

    public void ReddedilenleriAc() =>
        _isler.Baslat(iptal => IslemAsync(sp => ListedenAcAsync(sp, ReceteDurumu.Reddedildi, iptal), iptal));

    public void GidenKutusunuSimdiGonder() =>
        _isler.Baslat(iptal => IslemAsync(sp => SimdiGonderAsync(sp, iptal), iptal), "giden-kutusu-gonder");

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
            finally
            {
                _gorunum.BekleniyorGoster(false, null, false);
            }
            try
            {
                await YenileAsync(sp, iptal);
            }
            catch (Exception hata) when (hata is not OperationCanceledException || !iptal.IsCancellationRequested)
            {
                HatayiGoster(hata);
                _gorunum.SorguyuBitir(_receteId);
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
        if (!BilinenHataMi(hata) && hata is not KarekodTekrarHatasi)
        {
            HataYoneticisi.Gunluge("Reçete karşılama", hata);
        }
        _gorunum.MesajGoster(mesaj.Mesaj, mesaj.Renk);
    }

    private async Task YenileAsync(IServiceProvider sp, CancellationToken iptal)
    {
        var servis = sp.GetRequiredService<IReceteServisi>();
        var bekleyen = (await servis.DurumaGoreGetirAsync(ReceteDurumu.GidenKutusunda, iptal)).Count;
        var bugun = TurkiyeSaati.Bugun(_saat);
        var reddedilen = (await servis.DurumaGoreGetirAsync(ReceteDurumu.Reddedildi, iptal)).Count(r => TurkiyeSaati.Gun(r.SonIslemZamani) == bugun);
        var yarim = (await servis.DurumaGoreGetirAsync(ReceteDurumu.Taslak, iptal)).Count(r => r.Id != _receteId);
        _gorunum.GidenKutusuOzetiniGoster(bekleyen, reddedilen, yarim);

        if (_receteId is not { } id)
        {
            KontrolIptal();
            _gorunum.KontrolSonucunuGoster(null, false, null);
            _gorunum.ReceteyiGoster(null);
            _gorunum.OkutmayaOdaklan();
            return;
        }
        var recete = await servis.GetirAsync(id, iptal);
        if (recete.Durum == ReceteDurumu.Taslak && recete.TumKalemlerEslendiMi)
        {
            await servis.KatilimPayiHesaplaAsync(recete.Id, iptal);
            recete = await servis.GetirAsync(id, iptal);
        }
        var hasta = await sp.GetRequiredService<IHastaRepository>().GetirAsync(recete.HastaId, iptal);
        var baslik = BaslikOlustur(recete, hasta, bugun);

        decimal? kalan = null;
        if (_satisId is { } satisId)
        {
            var satis = await sp.GetRequiredService<ISatisServisi>().GetirAsync(satisId, iptal);
            if (satis.AcikMi && satis.KalanTutar > 0)
            {
                kalan = satis.KalanTutar;
            }
            else
            {
                _satisId = null;
            }
        }

        var odenmemisler = await servis.HastaninOdenecekReceteleriAsync(recete.HastaId, iptal);
        var odenecekler = _satisId is null && recete.OdenebilirMi
            ? odenmemisler.Select(r => new OdenecekRecete(r.Id, r.EReceteNo, DurumAdi(r.Durum), r.ToplamKatilimPayi, r.Id == recete.Id || !_secilmeyenler.Contains(r.Id))).ToList()
            : [];
        var digerler = _digerler.Where(n => !odenmemisler.Any(o => string.Equals(o.EReceteNo, n, StringComparison.OrdinalIgnoreCase))).ToList();
        _gorunum.ReceteyiGoster(new ReceteEkranVerisi(ReceteEkranOzeti.Olustur(recete), baslik, digerler, odenecekler, kalan));
        _gorunum.OkutmayaOdaklan();
        KontrolBaslat(recete.Id);
    }

    public const string KontrolHatasiMesaji = "Kontroller yapılamadı. İlaçları elle kontrol edin; reçeteyi F8 ile bekletip yeniden açınca kontrol tekrar denenir.";

    private void KontrolIptal()
    {
        _kontrolIptali?.Cancel();
        _kontrolIptali?.Dispose();
        _kontrolIptali = null;
        _kontrolEdilen = null;
        _kontrol = null;
    }

    private void KontrolBaslat(Guid receteId)
    {
        if (_kontrol?.ReceteId == receteId)
        {
            _gorunum.KontrolSonucunuGoster(_kontrol, false, null);
            return;
        }
        if (_kontrolEdilen == receteId)
        {
            return;
        }
        KontrolIptal();
        var iptal = new CancellationTokenSource();
        _kontrolIptali = iptal;
        _kontrolEdilen = receteId;
        _gorunum.KontrolSonucunuGoster(null, true, null);
        var kontrolIptali = iptal.Token;
        _isler.Baslat(isIptali => KontrolEtAsync(receteId, isIptali, kontrolIptali));
    }

    private async Task KontrolEtAsync(Guid receteId, CancellationToken isIptali, CancellationToken kontrolIptali)
    {
        using var bagli = CancellationTokenSource.CreateLinkedTokenSource(isIptali, kontrolIptali);
        var iptal = bagli.Token;
        try
        {
            var sonuc = await Task.Run(async () =>
            {
                await using var kapsam = _kapsamlar.CreateAsyncScope();
                var sp = kapsam.ServiceProvider;
                var recete = await sp.GetRequiredService<IReceteServisi>().GetirAsync(receteId, iptal);
                return await sp.GetRequiredService<ISutKontrolServisi>().KontrolEtAsync(recete, iptal);
            }, iptal);
            if (iptal.IsCancellationRequested || _kontrolEdilen != receteId)
            {
                return;
            }
            _kontrol = sonuc;
            _gorunum.KontrolSonucunuGoster(sonuc, false, null);
        }
        catch (Exception) when (iptal.IsCancellationRequested)
        {
        }
        catch (Exception hata)
        {
            if (_kontrolEdilen != receteId)
            {
                return;
            }
            HataYoneticisi.Gunluge("SUT kontrolü", hata);
            _gorunum.KontrolSonucunuGoster(null, false, KontrolHatasiMesaji);
        }
    }

    public static ReceteBasligi BaslikOlustur(Recete recete, Hasta? hasta, DateOnly bugun)
    {
        ArgumentNullException.ThrowIfNull(recete);
        var ad = hasta?.AdSoyad ?? "Hasta bulunamadı";
        var basHarfler = string.Concat(ad.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpper(p[0], System.Globalization.CultureInfo.GetCultureInfo("tr-TR"))));
        var parcalar = new List<string>();
        if (hasta?.TcKimlikNo is { } tc)
        {
            parcalar.Add("T.C. " + tc.Maskeli);
        }
        if (hasta?.Yas(bugun) is { } yas)
        {
            parcalar.Add($"{yas} yaş");
        }
        var statu = recete.KatilimStatusu switch
        {
            KatilimStatusu.Emekli => "emekli",
            KatilimStatusu.Muaf => "muaf",
            _ => "çalışan"
        };
        if (recete.KatilimStatusu != KatilimStatusu.Muaf && hasta?.Yas(bugun) is < Liganta.Core.DisSistemler.EReceteUretimi.ReceteBolumu.YetiskinYasi)
        {
            statu += " yakını";
        }
        var tur = ReceteServisi.ReceteTuruAdi(recete.ReceteTuru);
        var turMetni = char.ToUpper(tur[0], System.Globalization.CultureInfo.GetCultureInfo("tr-TR")) + tur[1..];
        if (recete.Kalemler.Any(k => k.RaporluMu))
        {
            turMetni += ", raporlu";
        }
        if (recete.ElleGirildi)
        {
            turMetni += ", elle girildi";
        }
        var hekim = recete.DoktorBransi is { Length: > 0 } brans ? $"{recete.DoktorAdi}, {brans}" : recete.DoktorAdi;
        return new ReceteBasligi(ad, basHarfler, string.Join(", ", parcalar), $"{recete.Kurum}, {statu}", recete.EReceteNo, turMetni, hekim);
    }

    public static string DurumAdi(ReceteDurumu durum) => durum switch
    {
        ReceteDurumu.Taslak => "Hazırlanıyor",
        ReceteDurumu.GidenKutusunda => "Giden kutusunda",
        ReceteDurumu.Karsilandi => "Provizyon alındı",
        ReceteDurumu.Reddedildi => "Reddedildi",
        ReceteDurumu.IptalEdildi => "İptal edildi",
        _ => durum.ToString()
    };

    private bool OdemeYarimMi => _satisId is not null;

    private async Task OkutAsync(IServiceProvider sp, string metin, CancellationToken iptal)
    {
        _gorunum.MesajiTemizle();
        if (_karekod.TryCoz(metin, out _))
        {
            if (_receteId is not { } id)
            {
                _gorunum.MesajGoster("Önce e-reçeteyi açın: e-reçete numarasını yazıp Enter'a basın, sonra kutuları okutun.", DurumRengi.Uyari);
                return;
            }
            var servis = sp.GetRequiredService<IReceteServisi>();
            var kutu = await servis.KarekodEsleAsync(id, metin, iptal);
            var recete = await servis.GetirAsync(id, iptal);
            var kalanKutu = recete.Kalemler.Sum(k => Math.Max(0, k.KutuAdedi - k.EslenenAdet));
            _gorunum.MesajGoster(kalanKutu == 0
                ? $"{kutu.UrunAdi} okutuldu. Bütün kutular tamam; tutarları kontrol edip F9 ile MEDULA'ya gönderin."
                : $"{kutu.UrunAdi} okutuldu. {kalanKutu} kutu daha okutulmalı.", DurumRengi.Uygun);
            return;
        }
        await SorgulaAsync(sp, metin, iptal);
    }

    private async Task SorgulaAsync(IServiceProvider sp, string eReceteNo, CancellationToken iptal)
    {
        if (OdemeYarimMi)
        {
            _gorunum.MesajGoster("Açık bir ödeme var. Önce ödemeyi alın ya da F8 ile bekletip yeni reçeteye geçin.", DurumRengi.Uyari);
            return;
        }
        var servis = sp.GetRequiredService<IReceteServisi>();
        _gorunum.MesajiTemizle();
        _gorunum.YukleniyorGoster(HastaGetiriliyorMetni, "E-reçete MEDULA'dan sorgulanıyor. MEDULA yanıt vermezse en fazla 20 saniye beklenir.");
        var sonuc = await servis.EReceteSorgulaAsync(eReceteNo, null, iptal);
        if (sonuc.HastaSecilmeliMi)
        {
            _gorunum.YukleniyorGoster(null, null);
            var secenekler = sonuc.HastaAdaylari!.Select(h => HastaSecenegiOlustur(h, TurkiyeSaati.Bugun(_saat))).ToList();
            if (_gorunum.HastaSec(secenekler) is not { } hastaId)
            {
                _gorunum.MesajGoster("Hasta seçilmediği için reçete açılmadı. Aynı adda birden çok hasta var; doğru kişiyi seçin.", DurumRengi.Uyari);
                return;
            }
            _gorunum.YukleniyorGoster(HastaGetiriliyorMetni, "E-reçete MEDULA'dan sorgulanıyor.");
            sonuc = await servis.EReceteSorgulaAsync(eReceteNo, hastaId, iptal);
        }
        if (sonuc.Recete is { } recete)
        {
            await ReceteyiAcAsync(sp, recete, iptal);
            _gorunum.MesajGoster(sonuc.YereldenGeldi ? $"{recete.EReceteNo} daha önce açılmıştı; kaldığınız yerden devam edin. {ReceteEkranOzeti.Olustur(recete).DurumMetni}" : sonuc.Mesaj, DurumRengi.Bilgi);
            return;
        }
        if (!sonuc.ElleGirilebilirMi)
        {
            _gorunum.MesajGoster(sonuc.Mesaj, DurumRengi.Uyari);
            return;
        }
        _gorunum.YukleniyorGoster(null, null);
        if (!_gorunum.OnayIste(sonuc.Mesaj, "Elle gir"))
        {
            _gorunum.MesajGoster("Reçete açılmadı. MEDULA dönünce numarayı yeniden okutabilirsiniz.", DurumRengi.Bilgi);
            return;
        }
        await ElleGirAsync(sp, eReceteNo, true, iptal);
    }

    public void ElleReceteGir(string? eReceteNo)
    {
        var temiz = MalKabulSunucusu.KarekodMetniniHazirla(eReceteNo);
        var no = temiz.Length == 0 || _karekod.TryCoz(temiz, out _) ? null : temiz;
        _isler.Baslat(iptal => IslemAsync(sp => ElleGirAsync(sp, no, false, iptal), iptal));
    }

    private async Task ElleGirAsync(IServiceProvider sp, string? eReceteNo, bool medulaYok, CancellationToken iptal)
    {
        if (OdemeYarimMi)
        {
            _gorunum.MesajGoster("Açık bir ödeme var. Önce ödemeyi alın ya da F8 ile bekletip yeni reçeteye geçin.", DurumRengi.Uyari);
            return;
        }
        var bugun = TurkiyeSaati.Bugun(_saat);
        var hastalar = (await sp.GetRequiredService<IHastaRepository>().TumunuGetirAsync(500, iptal))
            .Where(h => h.Aktif)
            .OrderBy(h => h.AdSoyad, StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"), true))
            .Select(h => HastaSecenegiOlustur(h, bugun))
            .ToList();
        if (_gorunum.ElleReceteIste(eReceteNo, hastalar, bugun, medulaYok) is not { } girdi)
        {
            _gorunum.MesajGoster("Elle giriş iptal edildi.", DurumRengi.Bilgi);
            return;
        }
        var elle = await sp.GetRequiredService<IReceteServisi>().ElleReceteOlusturAsync(girdi, iptal);
        await ReceteyiAcAsync(sp, elle, iptal);
        _gorunum.MesajGoster($"{elle.EReceteNo} elle girildi. Kutuları okutun; MEDULA'ya gönderince bağlantı yoksa giden kutusunda bekler.", DurumRengi.Uygun);
    }

    private async Task ReceteyiAcAsync(IServiceProvider sp, Recete recete, CancellationToken iptal)
    {
        _receteId = recete.Id;
        _satisId = null;
        _secilmeyenler.Clear();
        _digerler = [];
        if (recete.SatisId is { } satisId)
        {
            var satis = await sp.GetRequiredService<ISatisServisi>().GetirAsync(satisId, iptal);
            if (satis.AcikMi && satis.KalanTutar > 0)
            {
                _satisId = satisId;
            }
        }
        if (recete.ElleGirildi || recete.SatisId is not null)
        {
            return;
        }
        try
        {
            _digerler = await sp.GetRequiredService<IReceteServisi>().HastaninDigerEReceteleriAsync(recete.Id, iptal);
        }
        catch (Exception hata) when (hata is MedulaBaglantiHatasi or TimeoutException)
        {
            _digerler = [];
        }
    }

    public static HastaSecenegi HastaSecenegiOlustur(Hasta hasta, DateOnly bugun)
    {
        ArgumentNullException.ThrowIfNull(hasta);
        var parcalar = new List<string>();
        if (hasta.TcKimlikNo is { } tc)
        {
            parcalar.Add("T.C. " + tc.Maskeli);
        }
        if (hasta.Yas(bugun) is { } yas)
        {
            parcalar.Add($"{yas} yaş");
        }
        if (hasta.Telefon is { } telefon)
        {
            parcalar.Add(telefon.Maskeli);
        }
        return new HastaSecenegi(hasta.Id, hasta.AdSoyad, string.Join(", ", parcalar));
    }

    private async Task DemoKutuOkutAsync(IServiceProvider sp, CancellationToken iptal)
    {
        if (_receteId is not { } id)
        {
            _gorunum.MesajGoster("Önce bir e-reçete açın.", DurumRengi.Uyari);
            return;
        }
        var karekod = await sp.GetRequiredService<IReceteServisi>().DemoKarekodOnerAsync(id, iptal);
        if (karekod is null)
        {
            _gorunum.MesajGoster("Okutulacak kutu kalmadı ya da stokta bu reçeteye uygun satılabilir kutu yok.", DurumRengi.Bilgi);
            return;
        }
        await OkutAsync(sp, karekod, iptal);
    }

    private async Task SonKutuyuCikarAsync(IServiceProvider sp, Guid kalemId, CancellationToken iptal)
    {
        if (_receteId is not { } id)
        {
            return;
        }
        var servis = sp.GetRequiredService<IReceteServisi>();
        var recete = await servis.GetirAsync(id, iptal);
        var kalem = recete.Kalemler.FirstOrDefault(k => k.Id == kalemId);
        if (kalem is null || kalem.Kutular.Count == 0)
        {
            _gorunum.MesajGoster("Bu satırda çıkarılacak okutulmuş kutu yok.", DurumRengi.Bilgi);
            return;
        }
        var kutu = kalem.Kutular[^1];
        await servis.KutuEslemesiniKaldirAsync(id, kutu.Id, iptal);
        _gorunum.MesajGoster($"{kutu.UrunAdi} reçeteden çıkarıldı; kutu satılabilir stokta kaldı.", DurumRengi.Bilgi);
    }

    private async Task GonderAsync(IServiceProvider sp, CancellationToken iptal)
    {
        if (_receteId is not { } id)
        {
            _gorunum.MesajGoster("Gönderilecek reçete yok. Önce e-reçeteyi açın.", DurumRengi.Uyari);
            return;
        }
        var servis = sp.GetRequiredService<IReceteServisi>();
        var recete = await servis.GetirAsync(id, iptal);
        if (recete.Durum != ReceteDurumu.Taslak)
        {
            _gorunum.MesajGoster(ReceteEkranOzeti.Olustur(recete).DurumMetni, DurumRengi.Bilgi);
            return;
        }
        if (!recete.TumKalemlerEslendiMi)
        {
            _gorunum.MesajGoster(ReceteEkranOzeti.Olustur(recete).DurumMetni + " Okutulmayan satırlar \"Okutulmadı\" olarak görünüyor.", DurumRengi.Uyari);
            return;
        }
        _gorunum.MesajiTemizle();
        _gorunum.BekleniyorGoster(true, "Reçete MEDULA'ya gönderiliyor. MEDULA yanıt vermezse en fazla 20 saniye beklenir, sonra reçete giden kutusuna alınır.", false);
        var sonuc = await servis.KarsilaAsync(id, iptal);
        var renk = sonuc.ProvizyonAlindiMi ? DurumRengi.Uygun : sonuc.GidenKutusundaMi ? DurumRengi.Uyari : DurumRengi.Risk;
        _gorunum.MesajGoster(sonuc.Mesaj, renk);
    }

    private async Task OdemeAlAsync(IServiceProvider sp, OdemeTipi tip, CancellationToken iptal)
    {
        if (_receteId is not { } id)
        {
            _gorunum.MesajGoster("Ödemesi alınacak reçete yok.", DurumRengi.Uyari);
            return;
        }
        var servis = sp.GetRequiredService<IReceteServisi>();
        var satislar = sp.GetRequiredService<ISatisServisi>();
        var recete = await servis.GetirAsync(id, iptal);
        if (_satisId is null)
        {
            if (!recete.OdenebilirMi)
            {
                _gorunum.MesajGoster(ReceteEkranOzeti.Olustur(recete).DurumMetni, DurumRengi.Bilgi);
                return;
            }
            var adaylar = await servis.HastaninOdenecekReceteleriAsync(recete.HastaId, iptal);
            var secilenler = adaylar.Where(r => r.Id == id || !_secilmeyenler.Contains(r.Id)).Select(r => r.Id).ToList();
            var toplu = await servis.TekOdemedeToplaAsync(recete.HastaId, secilenler, iptal);
            _satisId = toplu.Satis.Id;
            if (toplu.HastaninOdeyecegi <= 0 || !toplu.Satis.AcikMi)
            {
                _satisId = null;
                _gorunum.MesajGoster($"{toplu.Receteler.Count} reçete tek fişte kapandı. Hastanın ödeyeceği tutar yok; kurum payı {Para.Metin(toplu.KurumToplami)}. Fiş no {toplu.Satis.SatisNo}.", DurumRengi.Uygun);
                return;
            }
        }
        var satisId = _satisId!.Value;
        var satis = await satislar.GetirAsync(satisId, iptal);
        var kalan = satis.KalanTutar;
        if (kalan <= 0)
        {
            _satisId = null;
            return;
        }
        using var vazgecme = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        if (tip == OdemeTipi.Kart)
        {
            _odemeIptali = vazgecme;
            var cihaz = sp.GetRequiredService<IPosServisi>().CihazAdi;
            _gorunum.BekleniyorGoster(true, $"{cihaz} cihazında {Para.Metin(kalan)} için kart bekleniyor. Müşteri kartı okutup onaylasın. Vazgeçmek için Esc.", true);
        }
        try
        {
            var sonuc = await satislar.OdemeAlAsync(satisId, tip, kalan, vazgecme.Token);
            if (!sonuc.Basarili)
            {
                _gorunum.MesajGoster(sonuc.Mesaj + " Reçeteler bu satışa bağlı kaldı; yeniden nakit ya da kartla deneyin.", sonuc.PosSonucu == PosSonucTuru.IptalEdildi ? DurumRengi.Uyari : DurumRengi.Risk);
                return;
            }
            if (sonuc.SatisTamamlandi)
            {
                _satisId = null;
                var guncel = await satislar.GetirAsync(satisId, iptal);
                _gorunum.MesajGoster($"Ödeme alındı: {Para.Metin(kalan)} {(tip == OdemeTipi.Kart ? "kartla" : "nakit")}. Fiş no {guncel.SatisNo}. Yeni reçete için e-reçete numarasını okutun.", DurumRengi.Uygun);
                return;
            }
            _gorunum.MesajGoster(sonuc.Mesaj, DurumRengi.Bilgi);
        }
        catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
        {
            _gorunum.MesajGoster(PosSonucu.IptalEdildi().Mesaj, DurumRengi.Uyari);
        }
        finally
        {
            _odemeIptali = null;
            _gorunum.BekleniyorGoster(false, null, false);
        }
    }

    private async Task YeniReceteAsync(IServiceProvider sp, CancellationToken iptal)
    {
        if (_receteId is not { } id)
        {
            _gorunum.MesajGoster(BaslangicMesaji, DurumRengi.Bilgi);
            return;
        }
        var recete = await sp.GetRequiredService<IReceteServisi>().GetirAsync(id, iptal);
        if (OdemeYarimMi && !_gorunum.OnayIste("Bu reçetelerin ödemesi alınmadı. Satış, Perakende satış ekranında yarım kalan satışlara düşer ve oradan tamamlanır. Yeni reçeteye geçilsin mi?", "Yeni reçeteye geç"))
        {
            return;
        }
        var mesaj = recete.Durum == ReceteDurumu.Taslak
            ? $"{recete.EReceteNo} beklemeye alındı. Okutulan kutular saklandı; \"Yarım kalan reçeteler\" listesinden dönebilirsiniz."
            : recete.OdenebilirMi
                ? $"{recete.EReceteNo} ödemesi alınmadan bırakıldı; aynı numarayı okutunca ödeme adımına dönersiniz."
                : BaslangicMesaji;
        _receteId = null;
        _satisId = null;
        _secilmeyenler.Clear();
        _digerler = [];
        _gorunum.MesajGoster(mesaj, DurumRengi.Bilgi);
    }

    private async Task ListedenAcAsync(IServiceProvider sp, ReceteDurumu durum, CancellationToken iptal)
    {
        var servis = sp.GetRequiredService<IReceteServisi>();
        var receteler = (await servis.DurumaGoreGetirAsync(durum, iptal)).Where(r => r.Id != _receteId).OrderByDescending(r => r.SonIslemZamani).ToList();
        var adlar = await sp.GetRequiredService<IHastaRepository>().AdlariGetirAsync(receteler.Select(r => r.HastaId).ToList(), iptal);
        var satirlar = receteler.Select(r => new ReceteListeSatiri(
            r.Id,
            r.EReceteNo,
            adlar.TryGetValue(r.HastaId, out var ad) ? ad : "-",
            DurumAdi(r.Durum),
            TurkiyeSaati.Yerel(r.SonIslemZamani).ToString("dd.MM.yyyy HH:mm"),
            r.Durum == ReceteDurumu.Reddedildi ? r.RetNedeni ?? string.Empty : r.SatisId is null ? "Ödemesi alınmadı" : "Ödemesi alındı")).ToList();
        var (baslik, aciklama, acma) = durum switch
        {
            ReceteDurumu.Taslak => ("Yarım kalan reçeteler", "Kutuları okutulurken bırakılan reçeteler. Seçip açınca kaldığınız yerden devam edersiniz.", "Aç"),
            ReceteDurumu.GidenKutusunda => ("Giden kutusu", "MEDULA'ya ulaşılamadığı için bekleyen reçeteler. Bilgileri kaybolmaz; bağlantı dönünce en eskiden başlayarak sırayla gönderilir.", "Aç"),
            _ => ("Reddedilen reçeteler", "MEDULA'nın reddettiği reçeteler ve nedenleri. Gerekirse hekimle görüşüp reçeteyi düzelttirin.", "Aç")
        };
        if (satirlar.Count == 0)
        {
            _gorunum.MesajGoster($"{baslik} listesi boş.", DurumRengi.Bilgi);
            return;
        }
        if (_gorunum.ReceteSec(baslik, aciklama, satirlar, acma) is not { } secilen)
        {
            return;
        }
        if (OdemeYarimMi)
        {
            _gorunum.MesajGoster("Açık bir ödeme var. Önce ödemeyi alın ya da F8 ile bekletin.", DurumRengi.Uyari);
            return;
        }
        var recete = receteler.First(r => r.Id == secilen);
        await ReceteyiAcAsync(sp, recete, iptal);
        _gorunum.MesajGoster($"{recete.EReceteNo} açıldı. {ReceteEkranOzeti.Olustur(recete).DurumMetni}", DurumRengi.Bilgi);
    }

    private async Task SimdiGonderAsync(IServiceProvider sp, CancellationToken iptal)
    {
        _gorunum.BekleniyorGoster(true, "Giden kutusundaki reçeteler MEDULA'ya gönderiliyor.", false);
        var sonuc = await sp.GetRequiredService<IGidenKutusuServisi>().BekleyenleriGonderAsync(true, iptal);
        _gorunum.MesajGoster(sonuc.Ozet, sonuc.BaglantiVarMi && !sonuc.BaskaGonderimSuruyordu ? (sonuc.Reddedilen > 0 ? DurumRengi.Uyari : DurumRengi.Uygun) : DurumRengi.Uyari);
    }
}
