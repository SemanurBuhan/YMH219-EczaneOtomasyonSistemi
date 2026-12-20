using Liganta.Core.Hastalar;

namespace Liganta.Core.Arayuzler;

public interface IHastaRepository
{
    Task<Hasta?> GetirAsync(Guid hastaId, CancellationToken iptal = default);

    Task<Hasta?> TcIleBulAsync(TcKimlikNo tcKimlikNo, CancellationToken iptal = default);

    Task<IReadOnlyList<Hasta>> TumunuGetirAsync(int enFazla = 500, CancellationToken iptal = default);

    Task<int> SayAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<Hasta>> AraAsync(string metin, int enFazla = 50, CancellationToken iptal = default);

    async Task<IReadOnlyDictionary<Guid, string>> AdlariGetirAsync(IReadOnlyCollection<Guid> hastaIdler, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(hastaIdler);
        var adlar = new Dictionary<Guid, string>();
        foreach (var id in hastaIdler.Distinct())
        {
            if (await GetirAsync(id, iptal) is { } hasta)
            {
                adlar[id] = hasta.AdSoyad;
            }
        }
        return adlar;
    }

    Task EkleAsync(Hasta hasta, CancellationToken iptal = default);

    Task GuncelleAsync(Hasta hasta, CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
