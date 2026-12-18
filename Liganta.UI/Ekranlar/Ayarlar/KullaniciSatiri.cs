using Liganta.Core.Zaman;
using System.Globalization;
using Liganta.Core.Kimlik;

namespace Liganta.UI.Ekranlar.Ayarlar;

public sealed class KullaniciSatiri
{
    private static readonly CultureInfo Kultur = CultureInfo.GetCultureInfo("tr-TR");

    public KullaniciSatiri(KullaniciListeSatiri kayit, DateTime simdi)
    {
        Kayit = kayit ?? throw new ArgumentNullException(nameof(kayit));
        SonGiris = SonGirisMetni(TurkiyeSaati.Yerel(kayit.SonGirisTarihi), simdi);
    }

    public KullaniciListeSatiri Kayit { get; }

    public Guid Id => Kayit.Id;

    public string Ad => Kayit.KendisiMi ? $"{Kayit.AdSoyad} (siz)" : Kayit.AdSoyad;

    public string KullaniciAdi => Kayit.KullaniciAdi;

    public string Rol => Kayit.RolAdi;

    public string NelerYapabilir => Kayit.NelerYapabilir;

    public string SonGiris { get; }

    public string Durum => Kayit.DurumMetni;

    private static string SonGirisMetni(DateTime? giris, DateTime simdi)
    {
        if (giris is null)
        {
            return "Henüz girmedi";
        }
        var gun = (simdi.Date - giris.Value.Date).Days;
        return gun switch
        {
            0 => $"Bugün {giris.Value:HH:mm}",
            1 => $"Dün {giris.Value:HH:mm}",
            _ => giris.Value.ToString("d MMMM yyyy", Kultur)
        };
    }
}
