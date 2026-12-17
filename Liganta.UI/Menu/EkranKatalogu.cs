using Liganta.Core.Arayuzler;
using Liganta.UI.Ekranlar.StokVeUrunler;
using Liganta.UI.Tema;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Menu;

public static class EkranKatalogu
{
    public static IReadOnlyList<EkranKaydi> Ekranlar { get; } =
    [
        new EkranKaydi(EkranGrubu.Urunler, "Stok ve ürünler", Keys.None, MenuSimgeleri.StokKutusu, StokVeUrunlerOlustur)
    ];

    private static Control StokVeUrunlerOlustur(IServiceProvider hizmetler)
    {
        var ekran = new StokVeUrunlerEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        ekran.SunucuBagla(new StokVeUrunlerSunucusu(
            ekran,
            hizmetler.GetRequiredService<IUrunRepository>(),
            hizmetler.GetRequiredService<IStokRepository>(),
            hizmetler.GetRequiredService<IStokServisi>(),
            hizmetler.GetRequiredService<TimeProvider>()));
        return ekran;
    }
}
