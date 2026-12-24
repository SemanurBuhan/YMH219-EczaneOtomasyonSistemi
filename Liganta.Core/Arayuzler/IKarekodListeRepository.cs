using Liganta.Core.Its;
using Liganta.Core.Stok;

namespace Liganta.Core.Arayuzler;

public interface IKarekodListeRepository
{
    Task<IReadOnlyList<KarekodKutu>> SeriNoIleBulAsync(string seriNo, CancellationToken iptal = default);

    Task DeaktivasyonEkleAsync(Deaktivasyon kayit, CancellationToken iptal = default);

    Task<IReadOnlyList<DeaktivasyonSatiri>> DeaktivasyonlariGetirAsync(CancellationToken iptal = default);

    Task BozukEkleAsync(BozukKarekod kayit, CancellationToken iptal = default);

    Task<BozukKarekod?> BozukGetirAsync(Guid id, CancellationToken iptal = default);

    Task<IReadOnlyList<BozukKarekodSatiri>> BozuklariGetirAsync(CancellationToken iptal = default);

    Task KaydetAsync(CancellationToken iptal = default);
}
