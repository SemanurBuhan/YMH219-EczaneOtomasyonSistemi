using DevExpress.XtraEditors;
using Liganta.Core.Gunluk;
using Liganta.Core.Isler;

namespace Liganta.UI.Uygulama;

public static class HataYoneticisi
{
    private static HataGunlugu _gunluk = new(HataGunlugu.VarsayilanKlasor(), TimeProvider.System);
    private static bool _mesajAcik;

    public static string GunlukKlasoru => _gunluk.Klasor;

    public static event EventHandler<Exception>? HataGosterildi;

    public static bool MesajKutusuGosterilsin { get; set; } = true;

    public static void Kur(HataGunlugu? gunluk = null)
    {
        if (gunluk is not null)
        {
            _gunluk = gunluk;
        }
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Bildir("Arayüz", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception hata)
            {
                Gunluge("Arka plan", hata);
            }
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            e.SetObserved();
            Gunluge("Gözlenmeyen görev", e.Exception);
        };
        IsTakipcisi.SahipsizHata += (_, bilgi) => IsHatasiniIsle("Arka plan işi", bilgi);
    }

    public static void IsHatasiniIsle(string kaynak, IsHatasiBilgisi bilgi)
    {
        ArgumentNullException.ThrowIfNull(bilgi);
        if (bilgi.IptalSirasinda)
        {
            Gunluge(kaynak + " (kapanırken)", bilgi.Hata);
            return;
        }
        Bildir(kaynak, bilgi.Hata);
    }

    public static void Gunluge(string kaynak, Exception hata) => _gunluk.Yaz(kaynak, hata);

    public static void Bildir(string kaynak, Exception hata, IWin32Window? sahip = null)
    {
        Gunluge(kaynak, hata);
        HataGosterildi?.Invoke(null, hata);
        if (!MesajKutusuGosterilsin || _mesajAcik)
        {
            return;
        }
        _mesajAcik = true;
        try
        {
            XtraMessageBox.Show(sahip, KullaniciHataMesaji.Olustur(hata, GunlukKlasoru), "Liganta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception gosterimHatasi)
        {
            Gunluge("Hata mesajı gösterilemedi", gosterimHatasi);
        }
        finally
        {
            _mesajAcik = false;
        }
    }
}
