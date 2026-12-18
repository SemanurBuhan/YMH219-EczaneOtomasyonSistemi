using Liganta.Core.Arayuzler;
using Liganta.Core.Stok;

namespace Liganta.Tests.Sahteler;

public sealed class SahteKarekodKutuRepository : IKarekodKutuRepository
{
    private readonly SahteStokRepository _stok;

    public SahteKarekodKutuRepository(SahteStokRepository stok)
    {
        _stok = stok;
    }

    public Task<KarekodKutu?> KutuGetirAsync(Guid kutuId, CancellationToken iptal = default)
        => Task.FromResult(_stok.Kutular.FirstOrDefault(k => k.Id == kutuId));
}
