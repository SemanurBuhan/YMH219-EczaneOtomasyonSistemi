using Liganta.Core.Arayuzler;
using Liganta.Data;
using Liganta.UI.Tema;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Ekranlar.Giris;

public static class GirisAkisi
{
    public static bool Calistir(IServiceProvider hizmetler, string? mesaj = null)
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
            sp.GetRequiredService<IAnaSayfaOzetServisi>(),
            new OrnekVeriYukleyici(
                hizmetler.GetRequiredService<IDbContextFactory<LigantaDbContext>>(),
                hizmetler.GetRequiredService<TimeProvider>())));
        if (!string.IsNullOrWhiteSpace(mesaj))
        {
            ekran.Shown += (_, _) => ekran.HataGoster(mesaj);
        }
        return ekran.ShowDialog() == DialogResult.OK;
    }
}
