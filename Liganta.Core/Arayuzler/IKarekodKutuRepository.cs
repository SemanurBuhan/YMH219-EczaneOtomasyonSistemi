using Liganta.Core.Stok;

namespace Liganta.Core.Arayuzler;

public interface IKarekodKutuRepository
{
    Task<KarekodKutu?> KutuGetirAsync(Guid kutuId, CancellationToken iptal = default);

    Task<bool> AyirAsync(Guid kutuId, DateTime zaman, CancellationToken iptal = default);

    Task<bool> AyirmayiBirakAsync(Guid kutuId, DateTime zaman, CancellationToken iptal = default);
}
