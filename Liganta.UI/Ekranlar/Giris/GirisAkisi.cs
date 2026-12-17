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
        using var ekran = new GirisEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        ekran.SunucuBagla(new GirisSunucusu(ekran, kapsam.ServiceProvider.GetRequiredService<IGirisServisi>()));
        return ekran.ShowDialog() == DialogResult.OK;
    }
}
