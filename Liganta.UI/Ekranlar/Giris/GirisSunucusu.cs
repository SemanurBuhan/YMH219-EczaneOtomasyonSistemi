using Liganta.Core.Arayuzler;

namespace Liganta.UI.Ekranlar.Giris;

public sealed class GirisSunucusu
{
    public const string BeklenmeyenHataMesaji = "Giriş yapılamadı. Veritabanı bağlantısını kontrol edin (Docker'da liganta-postgres açık olmalı), sonra yeniden deneyin.";

    private readonly IGirisGorunumu _gorunum;
    private readonly IGirisServisi _girisServisi;
    private bool _mesgul;

    public GirisSunucusu(IGirisGorunumu gorunum, IGirisServisi girisServisi)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(girisServisi);
        _gorunum = gorunum;
        _girisServisi = girisServisi;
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
