using Liganta.Core.Hastalar;

namespace Liganta.Core.Arayuzler;

public interface IKronikIlacRepository
{
    Task<KronikIlac?> GetirAsync(Guid id, CancellationToken iptal = default);

    Task<IReadOnlyList<KronikIlac>> HastaninIlaclariniGetirAsync(Guid hastaId, CancellationToken iptal = default);

    Task<IReadOnlyList<KronikIlac>> AktifleriGetirAsync(CancellationToken iptal = default);

    Task EkleAsync(KronikIlac ilac, CancellationToken iptal = default);

    Task GuncelleAsync(KronikIlac ilac, CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
