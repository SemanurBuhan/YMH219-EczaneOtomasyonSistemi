using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;

namespace Liganta.UI.Ekranlar.Ayarlar;

public sealed class KullaniciEkleSunucusu
{
    private readonly IKullaniciEkleGorunumu _gorunum;
    private readonly IKullaniciYonetimServisi _servis;

    public KullaniciEkleSunucusu(IKullaniciEkleGorunumu gorunum, IKullaniciYonetimServisi servis)
    {
        _gorunum = gorunum ?? throw new ArgumentNullException(nameof(gorunum));
        _servis = servis ?? throw new ArgumentNullException(nameof(servis));
    }

    public async Task<bool> KaydetAsync(CancellationToken iptal)
    {
        _gorunum.HatalariTemizle();
        _gorunum.MesgulGoster(true);
        try
        {
            var bilgi = new YeniKullaniciBilgisi(_gorunum.AdSoyad, _gorunum.KullaniciAdi, _gorunum.SeciliRol, _gorunum.Parola, _gorunum.ParolaTekrar);
            var sonuc = await _servis.EkleAsync(bilgi, iptal);
            return IslemSonucuGosterici.Isle(_gorunum, sonuc, KullaniciAlanlari.AdSoyad, KullaniciAlanlari.KullaniciAdi, KullaniciAlanlari.Rol, KullaniciAlanlari.Parola, KullaniciAlanlari.ParolaTekrar);
        }
        finally
        {
            _gorunum.MesgulGoster(false);
        }
    }
}
