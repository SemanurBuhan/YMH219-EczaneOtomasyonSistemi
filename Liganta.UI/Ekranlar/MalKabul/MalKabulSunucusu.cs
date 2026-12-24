using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.MalKabul;
using Liganta.UI.Uygulama;

namespace Liganta.UI.Ekranlar.MalKabul;

public sealed class MalKabulSunucusu : IAsyncDisposable
{
    public const string GorunurAyirici = "<GS>";

    public const string AlisFiyatiYokMesaji = "Alış fiyatı 0 olamaz. Alış fiyatı kutusuna kutunun fiyatını yazın, sonra karekodu yeniden okutun.";

    public const string BosKarekodMesaji = "Karekod boş. Kutunun üzerindeki karekodu okutucuyla okutun.";

    public const string BeklenmeyenHataMesaji = "Karekod alınamadı. Karekodu yeniden okutun; sorun sürerse ekranı kapatıp yeniden açın.";

    private static decimal _sonAlisFiyati;

    private readonly IMalKabulGorunumu _gorunum;
    private readonly IMalKabulOturumUretici _uretici;
    private readonly SynchronizationContext? _arayuz;
    private readonly object _kilit = new();
    private IMalKabulOturumu? _oturum;
    private EventHandler<MalKabulSatiriOlayBilgisi>? _isleyici;
    private int _oturumNo;
    private bool _eskiListeGorunuyor;
    private bool _bitiriliyor;
    private bool _kapandi;

    public MalKabulSunucusu(IMalKabulGorunumu gorunum, IMalKabulOturumUretici uretici, SynchronizationContext? arayuz = null)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(uretici);
        _gorunum = gorunum;
        _uretici = uretici;
        _arayuz = arayuz ?? SynchronizationContext.Current;
    }

    public static decimal SonAlisFiyati => _sonAlisFiyati;

    public static string KarekodMetniniHazirla(string? metin) =>
        (metin ?? string.Empty).Trim().Replace("|", GorunurAyirici, StringComparison.Ordinal);

    public bool Baslat()
    {
        try
        {
            YeniOturumBaslat();
            _gorunum.OzetGoster(MalKabulOzeti.Bos);
            return true;
        }
        catch (YetkisizIslemHatasi hata)
        {
            _gorunum.GirisiKapat(hata.Message);
            return false;
        }
        catch (Exception)
        {
            _gorunum.GirisiKapat("Mal kabul oturumu başlatılamadı. Ekranı kapatıp yeniden açın; sorun sürerse eczacıya haber verin.");
            return false;
        }
    }

    public void Okut(string? metin, decimal alisFiyati)
    {
        if (_oturum is null || _bitiriliyor || _kapandi)
        {
            return;
        }
        _gorunum.MesajiTemizle();
        var karekod = KarekodMetniniHazirla(metin);
        if (karekod.Length == 0)
        {
            _gorunum.HataGoster(BosKarekodMesaji);
            _gorunum.OkutmayaOdaklan();
            return;
        }
        if (alisFiyati <= 0)
        {
            _gorunum.HataGoster(AlisFiyatiYokMesaji);
            _gorunum.AlisFiyatinaOdaklan();
            return;
        }

        _sonAlisFiyati = alisFiyati;
        try
        {
            var oturum = _oturum;
            if (_eskiListeGorunuyor)
            {
                _eskiListeGorunuyor = false;
                _gorunum.SatirlariGoster([]);
            }
            var satir = oturum.Okut(karekod, alisFiyati);
            _gorunum.SatirEkle(MalKabulSatirKaydi.Olustur(satir));
            _gorunum.OzetGoster(oturum.Ozet);
            _gorunum.OkutmayiTemizle();
        }
        catch (Exception)
        {
            _gorunum.HataGoster(BeklenmeyenHataMesaji);
        }
        _gorunum.OkutmayaOdaklan();
    }

    public async Task DemoKutuOkutAsync(CancellationToken iptal = default)
    {
        if (_oturum is null || _bitiriliyor || _kapandi)
        {
            return;
        }
        try
        {
            if (await _uretici.DemoKutuUretAsync(iptal) is not { } kutu)
            {
                _gorunum.HataGoster("Kayıtlı ilaç yok. Önce ürün kartı açın ya da stok dosyası yükleyin.");
                return;
            }
            _gorunum.OkutmayaYaz(kutu.Karekod, kutu.AlisFiyati);
            Okut(kutu.Karekod, kutu.AlisFiyati);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata)
        {
            HataYoneticisi.Gunluge("Demo kutu okut", hata);
            _gorunum.HataGoster("Demo kutu üretilemedi. Yeniden deneyin.");
        }
    }

    public async Task BitirAsync(CancellationToken iptal = default)
    {
        if (_oturum is null || _bitiriliyor || _kapandi)
        {
            return;
        }
        _bitiriliyor = true;
        _gorunum.MesajiTemizle();
        _gorunum.BitirMesgulGoster(true);
        var eski = _oturum;
        try
        {
            await eski.TumuIsleninceyeKadarBekleAsync(iptal);
            var satirlar = eski.Satirlar.Select(MalKabulSatirKaydi.Olustur).ToList();
            var ozet = eski.Ozet;
            _gorunum.SatirlariGoster(satirlar);
            _gorunum.OzetGoster(ozet);

            await OturumuKapatAsync(eski);
            YeniOturumBaslat();
            _eskiListeGorunuyor = true;
            _gorunum.BilgiGoster(BitisMetni(ozet));
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            _gorunum.HataGoster("Mal kabulü bitirilemedi. Birkaç saniye sonra Mal kabulü bitir düğmesine yeniden basın.");
        }
        finally
        {
            _bitiriliyor = false;
            _gorunum.BitirMesgulGoster(false);
            _gorunum.OkutmayaOdaklan();
        }
    }

    public static string BitisMetni(MalKabulOzeti ozet)
    {
        ArgumentNullException.ThrowIfNull(ozet);
        if (ozet.OkutulanSayisi == 0)
        {
            return "Mal kabulü bitti. Hiç kutu okutulmadı; yeni oturum hazır.";
        }
        var sonuc = $"Mal kabulü bitti: {ozet.OkutulanSayisi} kutu okutuldu, {ozet.KabulSayisi} tanesi stoğa eklendi, {ozet.HataSayisi} tanesi hatalı.";
        return ozet.HataSayisi > 0
            ? $"{sonuc} Hatalı kutuları listede inceleyip yeniden okutun ya da ayrı kontrol edin. Yeni oturum hazır."
            : $"{sonuc} Yeni oturum hazır.";
    }

    public async ValueTask DisposeAsync()
    {
        IMalKabulOturumu? oturum;
        lock (_kilit)
        {
            _kapandi = true;
            oturum = _oturum;
        }
        if (oturum is not null)
        {
            try
            {
                await OturumuKapatAsync(oturum);
            }
            catch (Exception)
            {
            }
        }
    }

    private async Task OturumuKapatAsync(IMalKabulOturumu oturum)
    {
        lock (_kilit)
        {
            if (_isleyici is not null)
            {
                oturum.SatirArkaPlandaGuncellendi -= _isleyici;
                _isleyici = null;
            }
            _oturum = null;
            _oturumNo++;
        }
        await oturum.DisposeAsync();
    }

    private void YeniOturumBaslat()
    {
        var oturum = _uretici.Uret();
        int no;
        EventHandler<MalKabulSatiriOlayBilgisi> isleyici;
        lock (_kilit)
        {
            no = ++_oturumNo;
            isleyici = (_, e) => OturumGuncellendi(no, e);
            _isleyici = isleyici;
            _oturum = oturum;
        }
        oturum.SatirArkaPlandaGuncellendi += isleyici;
    }

    private void OturumGuncellendi(int no, MalKabulSatiriOlayBilgisi e)
    {
        var satir = MalKabulSatirKaydi.Olustur(e.Satir);
        var ozet = e.Ozet;
        if (_arayuz is null)
        {
            Uygula(no, satir, ozet);
            return;
        }
        _arayuz.Post(_ => Uygula(no, satir, ozet), null);
    }

    private void Uygula(int no, MalKabulSatirKaydi satir, MalKabulOzeti ozet)
    {
        if (_kapandi || no != _oturumNo)
        {
            return;
        }
        _gorunum.SatirGuncelle(satir);
        _gorunum.OzetGoster(ozet);
    }
}
