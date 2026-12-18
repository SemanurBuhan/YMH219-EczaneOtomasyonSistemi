using DevExpress.XtraEditors;
using System.Globalization;
using Liganta.UI.Ekranlar.Giris;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;

namespace Liganta.UI;

static class Program
{
    [STAThread]
    static void Main()
    {
        var turkce = new CultureInfo("tr-TR");
        CultureInfo.CurrentCulture = turkce;
        CultureInfo.CurrentUICulture = turkce;
        CultureInfo.DefaultThreadCurrentCulture = turkce;
        CultureInfo.DefaultThreadCurrentUICulture = turkce;

        ApplicationConfiguration.Initialize();
        WindowsFormsSettings.EnableFormSkins();
        using var tema = new TemaYoneticisi(new KullaniciAyarDeposu());
        tema.Baslat();

        UygulamaKokunu kok;
        try
        {
            kok = UygulamaKokunu.Olustur(new Ayarlar(), tema);
            kok.VeritabaniniHazirlaAsync().GetAwaiter().GetResult();
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show(
                "Liganta veritabanına bağlanamadı.\n\n" +
                "Yapılacaklar:\n" +
                "1. Docker'da liganta-postgres konteynerinin açık olduğunu kontrol edin (localhost:5433).\n" +
                "2. Bağlantı cümlesinin User Secrets'ta tanımlı olduğunu kontrol edin: dotnet user-secrets set \"ConnectionStrings:Liganta\" \"<bağlantı cümlesi>\"\n\n" +
                "Ayrıntı: " + hata.GetBaseException().Message,
                "Liganta",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        using (kok)
        {
            bool yenidenGiris;
            do
            {
                if (!GirisAkisi.Calistir(kok.Hizmetler))
                {
                    return;
                }
                using var anaPencere = new AnaPencere(kok.Hizmetler);
                Application.Run(anaPencere);
                yenidenGiris = anaPencere.OturumKapatildi;
            }
            while (yenidenGiris);
        }
    }
}
