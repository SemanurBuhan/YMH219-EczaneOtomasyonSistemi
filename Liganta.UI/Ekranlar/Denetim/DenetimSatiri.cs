using Liganta.Core.Zaman;
using Liganta.Core.Denetim;

namespace Liganta.UI.Ekranlar.Denetim;

public sealed record DenetimSatiri(DateTime Tarih, string KullaniciAdi, string IslemAdi, string Aciklama, Guid KayitId = default)
{
    public static DenetimSatiri Olustur(DenetimKaydi kayit)
    {
        ArgumentNullException.ThrowIfNull(kayit);
        return new DenetimSatiri(TurkiyeSaati.Yerel(kayit.Tarih), kayit.KullaniciAdi ?? "-", kayit.IslemAdi, kayit.Aciklama ?? string.Empty, kayit.Id);
    }
}
