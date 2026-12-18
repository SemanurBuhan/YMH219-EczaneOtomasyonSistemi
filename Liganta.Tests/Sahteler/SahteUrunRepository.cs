using Liganta.Core.Arayuzler;
using Liganta.Core.Urunler;

namespace Liganta.Tests.Sahteler;

public sealed class SahteUrunRepository : IUrunRepository
{
    public List<Urun> Urunler { get; } = [];

    public int KaydetSayisi { get; private set; }

    public int GuncelleSayisi { get; private set; }

    public Task<Urun?> GetirAsync(Guid id, CancellationToken iptal = default)
        => Task.FromResult(Urunler.FirstOrDefault(u => u.Id == id));

    public Task<IReadOnlyDictionary<Guid, string>> AdlariGetirAsync(IReadOnlyCollection<Guid> idler, CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyDictionary<Guid, string>>(Urunler.Where(u => idler.Contains(u.Id)).ToDictionary(u => u.Id, u => u.Ad));

    public Task<Urun?> BarkodlaBulAsync(Barkod barkod, CancellationToken iptal = default)
        => Task.FromResult(Urunler.FirstOrDefault(u => u.Barkod == barkod));

    public Task<IReadOnlyList<Urun>> AdaGoreAraAsync(string arananMetin, int enFazla = 50, CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<Urun>>(Urunler
            .Where(u => u.Ad.Contains(arananMetin, StringComparison.CurrentCultureIgnoreCase))
            .Take(enFazla)
            .ToList());

    public Task<IReadOnlyList<Urun>> ListeleAsync(bool sadeceAktifler = true, CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<Urun>>(Urunler.Where(u => !sadeceAktifler || u.Aktif).ToList());

    public Task EkleAsync(Urun urun, CancellationToken iptal = default)
    {
        Urunler.Add(urun);
        return Task.CompletedTask;
    }

    public Task GuncelleAsync(Urun urun, CancellationToken iptal = default)
    {
        GuncelleSayisi++;
        return Task.CompletedTask;
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default)
    {
        KaydetSayisi++;
        return Task.FromResult(0);
    }
}
