using Liganta.Core.Arayuzler;
using Liganta.Core.Eczane;

namespace Liganta.Tests.Sahteler;

public sealed class SahteEczaneBilgisiRepository : IEczaneBilgisiRepository
{
    public EczaneBilgisi? Bilgi { get; set; }

    public int KaydetSayisi { get; private set; }

    public Task<EczaneBilgisi?> GetirAsync(CancellationToken iptal = default) => Task.FromResult(Bilgi);

    public Task EkleAsync(EczaneBilgisi bilgi, CancellationToken iptal = default)
    {
        Bilgi = bilgi;
        return Task.CompletedTask;
    }

    public Task GuncelleAsync(EczaneBilgisi bilgi, CancellationToken iptal = default)
    {
        Bilgi = bilgi;
        return Task.CompletedTask;
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default)
    {
        KaydetSayisi++;
        return Task.FromResult(0);
    }
}
