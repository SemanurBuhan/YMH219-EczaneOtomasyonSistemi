using Liganta.Core.Dogrulama;
using Liganta.Core.Kimlik;

namespace Liganta.UI.Ekranlar.Ayarlar;

public static class IslemSonucuGosterici
{
    public static bool Isle(IIslemPenceresiGorunumu gorunum, KullaniciIslemSonucu sonuc, params string[] alanlar)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(sonuc);
        if (sonuc.Basarili)
        {
            gorunum.Kapat();
            return true;
        }
        var gosterilen = false;
        foreach (var alan in alanlar)
        {
            var hata = sonuc.Hatalar.IlkHata(alan);
            if (hata is not null)
            {
                gorunum.HataGoster(alan, hata);
                gosterilen = true;
            }
        }
        var genel = sonuc.Hatalar.IlkHata(DogrulamaSonucu.GenelAlan);
        if (genel is not null || !gosterilen)
        {
            gorunum.HataGoster(DogrulamaSonucu.GenelAlan, genel ?? sonuc.Mesaj);
        }
        return false;
    }
}
