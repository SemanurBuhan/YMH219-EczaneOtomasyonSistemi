using Liganta.Core.Arayuzler;
using Liganta.Core.Eczane;
using Liganta.Core.Kimlik;

namespace Liganta.UI.Ekranlar.Giris;

public sealed class GirisSunucusu
{
    public const string BeklenmeyenHataMesaji = "Giriş yapılamadı. Veritabanı bağlantısını kontrol edin (Docker'da liganta-postgres açık olmalı), sonra yeniden deneyin.";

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
    private bool _mesgul;

    public GirisSunucusu(
        IGirisGorunumu gorunum,
        IGirisServisi girisServisi,
        IGirisEkraniServisi ekranServisi,
        IIlkKurulumServisi kurulumServisi,
        IAnaSayfaOzetServisi ozetServisi)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(girisServisi);
        ArgumentNullException.ThrowIfNull(ekranServisi);
        ArgumentNullException.ThrowIfNull(kurulumServisi);
        ArgumentNullException.ThrowIfNull(ozetServisi);
        _gorunum = gorunum;
        _girisServisi = girisServisi;
        _ekranServisi = ekranServisi;
        _kurulumServisi = kurulumServisi;
        _ozetServisi = ozetServisi;
    }

    public async Task YukleAsync(CancellationToken iptal = default)
    {
        try
        {
            var bilgi = await _ekranServisi.BilgiGetirAsync(iptal);
            _gorunum.EczaneGoster(bilgi.EczaneMetni);
            if (bilgi.KurulumGerekli)
            {
                _gorunum.SolPaneliGoster("Hoş geldiniz.", "Kuruluma başlayalım.", ["Eczane bilgilerinizi ve eczacı hesabınızı sağdaki forma yazın."]);
                _gorunum.KurulumuGoster();
                return;
            }
            _gorunum.KutucuklariGoster(bilgi.Kutucuklar);
            var ozet = await _ozetServisi.OzetGetirAsync(iptal);
            _gorunum.SolPaneliGoster($"{ozet.Selam}.", ozet.IsSayisiMetni, ozet.Isler.Select(i => i.Baslik).ToList());
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            _gorunum.HataGoster(BeklenmeyenHataMesaji);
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
            var sonuc = await _girisServisi.GirisYapAsync(kullaniciAdi ?? string.Empty, parola ?? string.Empty, iptal);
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
            var sonuc = await _kurulumServisi.KurAsync(bilgi, iptal);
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
}
