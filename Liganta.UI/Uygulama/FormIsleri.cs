using Liganta.Core.Isler;

namespace Liganta.UI.Uygulama;

public static class FormIsleri
{
    public static IsTakipcisi Bagla(Form form, string kaynak)
    {
        ArgumentNullException.ThrowIfNull(form);
        var isler = new IsTakipcisi();
        isler.HataOlustu += (_, bilgi) => HataYoneticisi.IsHatasiniIsle(kaynak, bilgi);
        var kapanabilir = false;
        form.FormClosing += (_, e) =>
        {
            if (kapanabilir)
            {
                return;
            }
            if (isler.CalisanIsSayisi == 0)
            {
                kapanabilir = true;
                _ = isler.KapatAsync();
                return;
            }
            e.Cancel = true;
            var sonuc = form.DialogResult;
            _ = KapanisiBekleAsync(form, isler, sonuc, () => kapanabilir = true);
        };
        form.Disposed += (_, _) => _ = isler.KapatAsync();
        return isler;
    }

    private static async Task KapanisiBekleAsync(Form form, IsTakipcisi isler, DialogResult sonuc, Action izinVer)
    {
        await isler.KapatAsync();
        izinVer();
        try
        {
            if (!form.IsDisposed)
            {
                form.DialogResult = sonuc;
                form.Close();
            }
        }
        catch (Exception hata)
        {
            HataYoneticisi.Gunluge("Pencere kapanışı", hata);
        }
    }
}
