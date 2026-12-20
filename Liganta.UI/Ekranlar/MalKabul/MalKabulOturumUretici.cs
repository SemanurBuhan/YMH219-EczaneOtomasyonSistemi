using Liganta.Core.Arayuzler;
using Liganta.Core.MalKabul;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Ekranlar.MalKabul;

public sealed class MalKabulOturumUretici : IMalKabulOturumUretici
{
    private readonly IServiceScopeFactory _kapsamUretici;

    public MalKabulOturumUretici(IServiceScopeFactory kapsamUretici)
    {
        ArgumentNullException.ThrowIfNull(kapsamUretici);
        _kapsamUretici = kapsamUretici;
    }

    public IMalKabulOturumu Uret()
    {
        var kapsam = _kapsamUretici.CreateAsyncScope();
        try
        {
            var hizmetler = kapsam.ServiceProvider;
            var oturum = new MalKabulOturumu(
                new IslemBasinaKapsamliStokServisi(_kapsamUretici),
                hizmetler.GetRequiredService<Liganta.Core.Karekod.IKarekodCozucu>(),
                hizmetler.GetRequiredService<TimeProvider>(),
                hizmetler.GetRequiredService<IYetkiDenetleyici>());
            return new KapsamliMalKabulOturumu(kapsam, oturum);
        }
        catch
        {
            kapsam.Dispose();
            throw;
        }
    }
}
