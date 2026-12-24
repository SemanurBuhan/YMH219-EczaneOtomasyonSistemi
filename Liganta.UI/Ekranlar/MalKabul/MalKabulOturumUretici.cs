using Liganta.Core.Arayuzler;
using Liganta.Core.Karekod;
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

    public async Task<DemoKutu?> DemoKutuUretAsync(CancellationToken iptal = default)
    {
        await using var kapsam = _kapsamUretici.CreateAsyncScope();
        return await kapsam.ServiceProvider.GetRequiredService<IDemoKarekodServisi>().MalKabulIcinUretAsync(iptal);
    }

    public IMalKabulOturumu Uret()
    {
        var kapsam = _kapsamUretici.CreateAsyncScope();
        try
        {
            var hizmetler = kapsam.ServiceProvider;
            var oturum = new MalKabulOturumu(
                new IslemBasinaKapsamliStokServisi(_kapsamUretici),
                hizmetler.GetRequiredService<IKarekodCozucu>(),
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
