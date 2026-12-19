using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.UrunKarti;

namespace Liganta.UI.Ekranlar.UrunKarti;

public sealed class UrunKartiSunucusu
{
    public const int IlacKdvOrani = 10;

    public const int IlacDisiKdvOrani = 20;

    public const string FiyatOnayDugmesi = "Fiyatı kaydet";

    public const string BeklenmeyenHataMesaji = "Ürün kaydedilemedi. Veritabanı bağlantısını kontrol edip Kaydet'e yeniden basın; sorun sürerse eczacıya haber verin.";

    private readonly IUrunKartiGorunumu _gorunum;
    private readonly IUrunKartiServisi _servis;
    private readonly IYetkiDenetleyici _yetki;
    private readonly SemaphoreSlim _veriKilidi;
    private readonly Guid? _urunId;
    private bool _kdvDokunuldu;
    private uint? _acilanSurum;
    private bool _kaydediliyor;

    public UrunKartiSunucusu(
        IUrunKartiGorunumu gorunum,
        IUrunKartiServisi servis,
        IYetkiDenetleyici yetki,
        SemaphoreSlim veriKilidi,
        Guid? urunId)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(servis);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(veriKilidi);
        _gorunum = gorunum;
        _servis = servis;
        _yetki = yetki;
        _veriKilidi = veriKilidi;
        _urunId = urunId;
    }

    public bool YeniUrunMu => _urunId is null;

    private async Task<UrunKartiKayitSonucu> GonderAsync(UrunKartiBilgisi bilgi, CancellationToken iptal)
    {
        await _veriKilidi.WaitAsync(iptal);
        try
        {
            return _urunId is { } id
                ? await _servis.GuncelleAsync(id, bilgi, iptal)
                : await _servis.YeniUrunEkleAsync(bilgi, iptal);
        }
        finally
        {
            _veriKilidi.Release();
        }
    }

    public async Task YukleAsync(CancellationToken iptal = default)
    {
        var fiyatDegistirilebilir = YeniUrunMu || _yetki.YetkisiVarMi(Yetki.FiyatOnayi);
        if (_urunId is not { } id)
        {
            _kdvDokunuldu = false;
            _gorunum.KartiGoster(
                new UrunKartiBilgisi { Tur = UrunKartiTuru.Ilac, KdvOrani = IlacKdvOrani },
                true,
                fiyatDegistirilebilir);
            return;
        }

        _gorunum.MesgulGoster(true);
        try
        {
            await _veriKilidi.WaitAsync(iptal);
            UrunKartiBilgisi? bilgi;
            try
            {
                bilgi = await _servis.KartiGetirAsync(id, iptal);
            }
            finally
            {
                _veriKilidi.Release();
            }

            if (bilgi is null)
            {
                _gorunum.GenelHataGoster("Ürün bulunamadı. Liste değişmiş olabilir; pencereyi kapatıp ürünü yeniden arayın.");
                return;
            }
            _kdvDokunuldu = true;
            _acilanSurum = bilgi.Surum;
            _gorunum.KartiGoster(bilgi, false, fiyatDegistirilebilir);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata)
        {
            _gorunum.GenelHataGoster($"Ürün kartı açılamadı. Pencereyi kapatıp yeniden deneyin. Ayrıntı: {hata.GetBaseException().Message}");
        }
        finally
        {
            _gorunum.MesgulGoster(false);
        }
    }

    public void TurDegisti(UrunKartiTuru tur)
    {
        if (YeniUrunMu && !_kdvDokunuldu)
        {
            _gorunum.KdvOner(tur == UrunKartiTuru.Ilac ? IlacKdvOrani : IlacDisiKdvOrani);
        }
    }

    public void KdvElleDegistirildi() => _kdvDokunuldu = true;

    public void AlanDegisti(string alan) => _gorunum.AlanHatasiniTemizle(alan);

    public async Task KaydetAsync(CancellationToken iptal = default)
    {
        if (_kaydediliyor)
        {
            return;
        }
        _kaydediliyor = true;
        _gorunum.MesgulGoster(true);
        try
        {
            var bilgi = _gorunum.BilgiOku();
            bilgi.Surum = _acilanSurum;
            var sonuc = await GonderAsync(bilgi, iptal);
            if (sonuc.FiyatUyarisi is { } uyari)
            {
                if (!_gorunum.OnayIste($"Fiyatı kaydetmeden önce kontrol edin. {uyari}{Environment.NewLine}{Environment.NewLine}{UrunKartiKayitSonucu.FiyatOnayMetni}", FiyatOnayDugmesi))
                {
                    return;
                }
                bilgi.FiyatUyarisiOnaylandi = true;
                sonuc = await GonderAsync(bilgi, iptal);
            }

            if (sonuc.Basarili)
            {
                _gorunum.Kapat(sonuc.UrunId!.Value);
                return;
            }
            _gorunum.DogrulamaGoster(sonuc.Dogrulama);
        }
        catch (OperationCanceledException)
        {
        }
        catch (YetkisizIslemHatasi hata)
        {
            _gorunum.GenelHataGoster(hata.Message);
        }
        catch (Exception)
        {
            _gorunum.GenelHataGoster(BeklenmeyenHataMesaji);
        }
        finally
        {
            _kaydediliyor = false;
            _gorunum.MesgulGoster(false);
        }
    }
}
