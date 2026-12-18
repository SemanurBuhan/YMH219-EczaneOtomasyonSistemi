using Liganta.Core.Arayuzler;
using Liganta.Core.Fiyatlar;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.UI.Ekranlar.Denetim;
using Liganta.UI.Ekranlar.FiyatOnayi;
using Liganta.UI.Ekranlar.MalKabul;
using Liganta.UI.Ekranlar.Sayim;
using Liganta.UI.Ekranlar.SiparisVeAlim;
using Liganta.UI.Ekranlar.StokVeUrunler;
using Liganta.UI.Ekranlar.UrunKarti;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Menu;

public static class EkranKatalogu
{
    public static IReadOnlyList<EkranKaydi> Ekranlar { get; } =
    [
        new EkranKaydi(EkranGrubu.Urunler, "Stok ve ürünler", Keys.None, MenuSimgeleri.StokKutusu, StokVeUrunlerOlustur, Yetki.StokGoruntuleme),
        new EkranKaydi(EkranGrubu.Urunler, "Sipariş ve alım", Keys.F7, MenuSimgeleri.SiparisVeAlim, SiparisVeAlimOlustur, Yetki.MalKabul),
        new EkranKaydi(EkranGrubu.Yonetim, "Denetim kaydı", Keys.None, MenuSimgeleri.DenetimKalkani, DenetimKaydiOlustur, Yetki.DenetimKaydi)
    ];

    public static Control AltEkranOlustur(AltEkranTuru tur, IServiceProvider hizmetler) => tur switch
    {
        AltEkranTuru.StokSayimi => StokSayimiOlustur(hizmetler),
        AltEkranTuru.FiyatOnayi => FiyatOnayiOlustur(hizmetler),
        _ => throw new ArgumentOutOfRangeException(nameof(tur), tur, "Tanımsız alt ekran.")
    };

    private static Control FiyatOnayiOlustur(IServiceProvider hizmetler)
    {
        var ekran = new FiyatOnayiEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        ekran.SunucuBagla(new FiyatOnayiSunucusu(
            ekran,
            hizmetler.GetRequiredService<IFiyatListesiServisi>(),
            hizmetler.GetRequiredService<FiyatListesiOkuyucu>(),
            hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit));
        return ekran;
    }

    private static Control DenetimKaydiOlustur(IServiceProvider hizmetler)
    {
        var ekran = new DenetimKaydiEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        ekran.SunucuBagla(new DenetimKaydiSunucusu(
            ekran,
            hizmetler.GetRequiredService<IDenetimKaydiRepository>(),
            hizmetler.GetRequiredService<IKullaniciRepository>(),
            hizmetler.GetRequiredService<TimeProvider>(),
            hizmetler.GetRequiredService<IYetkiDenetleyici>(),
            hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit));
        return ekran;
    }

    private static Control StokSayimiOlustur(IServiceProvider hizmetler)
    {
        var ekran = new StokSayimiEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        ekran.SunucuBagla(new StokSayimiSunucusu(
            ekran,
            hizmetler.GetRequiredService<IStokSayimServisi>(),
            hizmetler.GetRequiredService<IUrunRepository>(),
            hizmetler.GetRequiredService<IKarekodCozucu>(),
            hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit));
        return ekran;
    }

    private static Control SiparisVeAlimOlustur(IServiceProvider hizmetler)
    {
        var malKabul = new MalKabulEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        malKabul.SunucuBagla(new MalKabulSunucusu(malKabul, hizmetler.GetRequiredService<IMalKabulOturumUretici>()));
        var ekran = new SiparisVeAlimEkrani();
        ekran.MalKabulBagla(malKabul);
        return ekran;
    }

    private static Control StokVeUrunlerOlustur(IServiceProvider hizmetler)
    {
        var tema = hizmetler.GetRequiredService<TemaYoneticisi>();
        var yetki = hizmetler.GetRequiredService<IYetkiDenetleyici>();
        var kilit = hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit;
        var ekran = new StokVeUrunlerEkrani(tema);
        ekran.UrunKartiPenceresiBagla(new UrunKartiPenceresi(tema, hizmetler.GetRequiredService<IUrunKartiServisi>(), yetki, kilit));
        ekran.SunucuBagla(new StokVeUrunlerSunucusu(
            ekran,
            hizmetler.GetRequiredService<IUrunRepository>(),
            hizmetler.GetRequiredService<IStokRepository>(),
            hizmetler.GetRequiredService<IStokServisi>(),
            hizmetler.GetRequiredService<TimeProvider>(),
            yetki,
            kilit));
        return ekran;
    }
}
