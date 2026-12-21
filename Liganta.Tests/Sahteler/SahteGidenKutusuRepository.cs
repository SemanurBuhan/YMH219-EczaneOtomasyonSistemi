using Liganta.Core.Arayuzler;
using Liganta.Core.GidenKutusu;

namespace Liganta.Tests.Sahteler;

public sealed class SahteGidenKutusuRepository : IGidenKutusuRepository
{
    public List<GidenMesaj> Mesajlar { get; } = [];

    public int KaydetSayisi { get; private set; }

    public Task<IReadOnlyList<GidenMesaj>> BekleyenleriGetirAsync(int enFazla = 50, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<GidenMesaj>>(Mesajlar.Where(m => m.BekliyorMu).OrderBy(m => m.OlusturmaZamani).Take(enFazla).ToList());

    public Task<int> BekleyenSayisiAsync(CancellationToken iptal = default) => Task.FromResult(Mesajlar.Count(m => m.BekliyorMu));

    public Task<GidenMesaj?> KayitIcinGetirAsync(Guid ilgiliKayitId, CancellationToken iptal = default) =>
        Task.FromResult(Mesajlar.LastOrDefault(m => m.IlgiliKayitId == ilgiliKayitId));

    public Task EkleAsync(GidenMesaj mesaj, CancellationToken iptal = default)
    {
        Mesajlar.Add(mesaj);
        return Task.CompletedTask;
    }

    public Task GuncelleAsync(GidenMesaj mesaj, CancellationToken iptal = default) => Task.CompletedTask;

    public Task<int> KaydetAsync(CancellationToken iptal = default)
    {
        KaydetSayisi++;
        return Task.FromResult(1);
    }
}
