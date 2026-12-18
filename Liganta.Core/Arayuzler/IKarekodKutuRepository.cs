using Liganta.Core.Stok;

namespace Liganta.Core.Arayuzler;

public interface IKarekodKutuRepository
{
    Task<KarekodKutu?> KutuGetirAsync(Guid kutuId, CancellationToken iptal = default);
}
