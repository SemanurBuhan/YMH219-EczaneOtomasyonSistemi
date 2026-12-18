using Liganta.Core.Eczane;

namespace Liganta.Core.Arayuzler;

public interface IEczaneBilgisiRepository
{
    Task<EczaneBilgisi?> GetirAsync(CancellationToken iptal = default);

    Task EkleAsync(EczaneBilgisi bilgi, CancellationToken iptal = default);

    Task GuncelleAsync(EczaneBilgisi bilgi, CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
