using Liganta.Core.Arayuzler;
using Liganta.Core.Isler;
using Liganta.Core.Kimlik;
using Liganta.UI.Ekranlar.Denetim;
using Liganta.UI.Ekranlar.Raporlar;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Menu;

public static class RaporKatalogu
{
    public static IReadOnlyList<RaporKaydi> Raporlar { get; } =
    [
        new RaporKaydi("Günlük satış özeti", h => Aktarmali(new GunlukSatisBolumu(Tema(h), h.GetRequiredService<IRaporServisi>(), Kilit(h), Isler(h)), h), Yetki.Raporlar),
        new RaporKaydi("En çok satanlar", h => Aktarmali(new CokSatanlarBolumu(Tema(h), h.GetRequiredService<IRaporServisi>(), Kilit(h), Isler(h)), h), Yetki.Raporlar),
        new RaporKaydi("Açık veresiyeler", h => Aktarmali(new AcikVeresiyeBolumu(Tema(h), h.GetRequiredService<ICariServisi>(), Kilit(h), Isler(h)), h), Yetki.CariVeVeresiye),
        new RaporKaydi("Kullanıcı işlem kaydı", KullaniciIslemKaydiOlustur, Yetki.DenetimKaydi)
    ];

    private static TemaYoneticisi Tema(IServiceProvider hizmetler) => hizmetler.GetRequiredService<TemaYoneticisi>();

    private static SemaphoreSlim Kilit(IServiceProvider hizmetler) => hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit;

    private static IsTakipcisi Isler(IServiceProvider hizmetler) => hizmetler.GetRequiredService<IsTakipcisi>();

    private static TabloBolumu<TSatir> Aktarmali<TSatir>(TabloBolumu<TSatir> bolum, IServiceProvider hizmetler)
        where TSatir : class
    {
        if (hizmetler.GetRequiredService<IYetkiDenetleyici>().YetkisiVarMi(Yetki.DisaAktarma))
        {
            bolum.AktarmayiAc();
        }
        return bolum;
    }

    private static Control KullaniciIslemKaydiOlustur(IServiceProvider hizmetler)
    {
        var ekran = new DenetimKaydiEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        ekran.SunucuBagla(new DenetimKaydiSunucusu(
            ekran,
            hizmetler.GetRequiredService<IDenetimKaydiRepository>(),
            hizmetler.GetRequiredService<IKullaniciRepository>(),
            hizmetler.GetRequiredService<TimeProvider>(),
            hizmetler.GetRequiredService<IYetkiDenetleyici>(),
            hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit,
            hizmetler.GetRequiredService<IDenetimZinciriServisi>()),
            hizmetler.GetRequiredService<IsTakipcisi>());
        return ekran;
    }
}
