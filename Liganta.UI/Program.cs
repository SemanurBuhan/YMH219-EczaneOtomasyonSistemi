using DevExpress.XtraEditors;
using Liganta.Core.Arayuzler;
using Liganta.Core.Gunluk;
using System.Globalization;
using Liganta.UI.Ekranlar.Giris;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;
using Microsoft.Extensions.DependencyInjection;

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
        HataYoneticisi.Kur();
        WindowsFormsSettings.EnableFormSkins();
        using var tema = new TemaYoneticisi(new KullaniciAyarDeposu());
        tema.Baslat();

        var kok = VeritabaninaBaglan(tema);
        if (kok is null)
        {
            return;
        }

        using (kok)
        {
            using var temizleyici = new AskidakiKutuTemizleyici(
                kok.Hizmetler.GetRequiredService<IServiceScopeFactory>(),
                TimeProvider.System,
                HataYoneticisi.Gunluge);
            temizleyici.BirKezCalistirAsync().GetAwaiter().GetResult();
            temizleyici.Baslat();
            using var gidenKutusu = new GidenKutusuGondericisi(
                kok.Hizmetler.GetRequiredService<IServiceScopeFactory>(),
                TimeProvider.System,
                HataYoneticisi.Gunluge,
                kok.Hizmetler.GetRequiredService<ISimulatorAyarlari>());
            gidenKutusu.Baslat();
            bool yenidenGiris;
            string? girisMesaji = null;
            do
            {
                if (!GirisAkisi.Calistir(kok.Hizmetler, girisMesaji))
                {
                    return;
                }
                using var anaPencere = new AnaPencere(kok.Hizmetler);
                Application.Run(anaPencere);
                yenidenGiris = anaPencere.OturumKapatildi;
                girisMesaji = anaPencere.GirisMesaji;
            }
            while (yenidenGiris);
        }
    }

    private static UygulamaKokunu? VeritabaninaBaglan(TemaYoneticisi tema)
    {
        while (true)
        {
            UygulamaKokunu? kok = null;
            try
            {
                kok = UygulamaKokunu.Olustur(new Ayarlar(), tema);
                kok.VeritabaniniHazirlaAsync().GetAwaiter().GetResult();
                return kok;
            }
            catch (Exception hata)
            {
                kok?.Dispose();
                HataYoneticisi.Gunluge("Açılış", hata);
                var cevap = XtraMessageBox.Show(
                    "Liganta veritabanına bağlanamadı.\n\n" +
                    "Yapılacaklar:\n" +
                    "1. Docker Desktop'ta liganta-postgres konteynerinin açık olduğunu kontrol edin (localhost:5433).\n" +
                    "2. Bağlantı cümlesinin User Secrets'ta tanımlı olduğunu kontrol edin: dotnet user-secrets set \"ConnectionStrings:Liganta\" \"<bağlantı cümlesi>\"\n" +
                    "3. Konteyner açıldıktan sonra \"Yeniden dene\" düğmesine basın.\n\n" +
                    "Ayrıntı: " + HassasBilgiTemizleyici.Temizle(hata.GetBaseException().Message),
                    "Liganta",
                    MessageBoxButtons.RetryCancel,
                    MessageBoxIcon.Error);
                if (cevap != DialogResult.Retry)
                {
                    return null;
                }
            }
        }
    }
}
