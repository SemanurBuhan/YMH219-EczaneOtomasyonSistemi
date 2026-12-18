using Liganta.Core.Arayuzler;
using Liganta.UI.Tema;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Ekranlar.Giris;

public static class GirisAkisi
{
    public static bool Calistir(IServiceProvider hizmetler)
    {
        ArgumentNullException.ThrowIfNull(hizmetler);
        using var kapsam = hizmetler.CreateScope();
        var sp = kapsam.ServiceProvider;
        using var ekran = new GirisEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        ekran.SunucuBagla(new GirisSunucusu(
            ekran,
            sp.GetRequiredService<IGirisServisi>(),
            sp.GetRequiredService<IGirisEkraniServisi>(),
            sp.GetRequiredService<IIlkKurulumServisi>(),
            sp.GetRequiredService<IAnaSayfaOzetServisi>()));
        return ekran.ShowDialog() == DialogResult.OK;
    }
}
