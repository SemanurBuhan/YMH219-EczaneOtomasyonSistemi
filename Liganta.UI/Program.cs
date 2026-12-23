using DevExpress.XtraEditors;
using Liganta.Core.Arayuzler;
using System.Globalization;
using Liganta.UI.Ekranlar.Acilis;
using Liganta.UI.Ekranlar.Giris;
using Liganta.UI.Kurulum;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI;

static class Program
{
    [STAThread]
    static void Main(string[] argumanlar)
    {
        var turkce = new CultureInfo("tr-TR");
        CultureInfo.CurrentCulture = turkce;
        CultureInfo.CurrentUICulture = turkce;
        CultureInfo.DefaultThreadCurrentCulture = turkce;
        CultureInfo.DefaultThreadCurrentUICulture = turkce;

        ApplicationConfiguration.Initialize();
        HataYoneticisi.Kur();
        WindowsFormsSettings.EnableFormSkins();
        var ortam = CalismaOrtami.Simdiki;
        using var tekKopya = ortam.KuruluMu ? new Mutex(false, CalismaOrtami.TekKopyaAdi) : null;
        if (!SirayiAl(tekKopya))
        {
            XtraMessageBox.Show("Liganta zaten açık. Görev çubuğundaki pencereye geçin.", "Liganta", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            if (argumanlar.Contains(CalismaOrtami.SunucuyuDurdurArgumani))
            {
                return;
            }
            using var tema = new TemaYoneticisi(new KullaniciAyarDeposu());
            tema.Baslat();
            Calistir(ortam, tema);
        }
        finally
        {
            SunucuyuDurdur(ortam);
            tekKopya?.ReleaseMutex();
        }
    }

    private static bool SirayiAl(Mutex? tekKopya)
    {
        try
        {
            return tekKopya?.WaitOne(TimeSpan.FromSeconds(3)) ?? true;
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }

    private static void SunucuyuDurdur(CalismaOrtami ortam)
    {
        try
        {
            if (ortam.Sunucu is { } sunucu)
            {
                Task.Run(() => sunucu.DurdurAsync()).GetAwaiter().GetResult();
            }
        }
        catch (Exception hata)
        {
            HataYoneticisi.Gunluge("Veritabanı kapanışı", hata);
        }
    }

    private static void Calistir(CalismaOrtami ortam, TemaYoneticisi tema)
    {
        var kok = VeritabaninaBaglan(ortam, tema);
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
            using var itsGorevlisi = new ItsGorevlisi(
                kok.Hizmetler.GetRequiredService<IServiceScopeFactory>(),
                TimeProvider.System,
                HataYoneticisi.Gunluge,
                kok.Hizmetler.GetRequiredService<ISimulatorAyarlari>());
            itsGorevlisi.Baslat();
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

    private static UygulamaKokunu? VeritabaninaBaglan(CalismaOrtami ortam, TemaYoneticisi tema)
    {
        UygulamaKokunu? kok = null;
        using var acilis = new AcilisEkrani(tema.Etkin, async (ilerleme, iptal) =>
        {
            var yeni = UygulamaKokunu.Olustur(await ortam.AyarlariHazirlaAsync(ilerleme, iptal), tema);
            try
            {
                await yeni.VeritabaniniHazirlaAsync(iptal, ilerleme);
                kok = yeni;
            }
            catch
            {
                yeni.Dispose();
                throw;
            }
        });
        return acilis.ShowDialog() == DialogResult.OK ? kok : null;
    }
}
