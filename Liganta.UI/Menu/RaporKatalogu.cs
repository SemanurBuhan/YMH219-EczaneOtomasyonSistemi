using Liganta.Core.Arayuzler;
using Liganta.Core.Isler;
using Liganta.Core.Kimlik;
using Liganta.UI.Ekranlar.Denetim;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Menu;

public static class RaporKatalogu
{
    public static IReadOnlyList<RaporKaydi> Raporlar { get; } =
    [
        new RaporKaydi("Kasa ve personel", "Kullanıcı işlem kaydı", KullaniciIslemKaydiOlustur, Yetki.DenetimKaydi)
    ];

    private static Control KullaniciIslemKaydiOlustur(IServiceProvider hizmetler)
    {
        var ekran = new DenetimKaydiEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        ekran.SunucuBagla(new DenetimKaydiSunucusu(
            ekran,
            hizmetler.GetRequiredService<IDenetimKaydiRepository>(),
            hizmetler.GetRequiredService<IKullaniciRepository>(),
            hizmetler.GetRequiredService<TimeProvider>(),
            hizmetler.GetRequiredService<IYetkiDenetleyici>(),
            hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit),
            hizmetler.GetRequiredService<IsTakipcisi>());
        return ekran;
    }
}
