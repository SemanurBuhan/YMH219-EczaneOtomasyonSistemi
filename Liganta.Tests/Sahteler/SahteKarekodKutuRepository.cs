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

    public int AyirmaSayisi { get; private set; }

    public Task<bool> AyirAsync(Guid kutuId, DateTime zaman, CancellationToken iptal = default)
    {
        lock (_stok.Kutular)
        {
            AyirmaSayisi++;
            var kutu = _stok.Kutular.FirstOrDefault(k => k.Id == kutuId);
            if (kutu is null || !kutu.StoktaMi)
            {
                return Task.FromResult(false);
            }
            kutu.Ayir(zaman);
            return Task.FromResult(true);
        }
    }

    public Task<bool> AyirmayiBirakAsync(Guid kutuId, DateTime zaman, CancellationToken iptal = default)
    {
        lock (_stok.Kutular)
        {
            var kutu = _stok.Kutular.FirstOrDefault(k => k.Id == kutuId);
            if (kutu is null || !kutu.AyrildiMi)
            {
                return Task.FromResult(false);
            }
            kutu.AyirmayiBirak(zaman);
            return Task.FromResult(true);
        }
    }
}
