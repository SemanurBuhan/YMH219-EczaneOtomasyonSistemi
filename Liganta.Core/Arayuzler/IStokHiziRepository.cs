using Liganta.Core.Siparisler;

namespace Liganta.Core.Arayuzler;

public interface IStokHiziRepository
{
    Task<IReadOnlyList<StokHizi>> HizlariGetirAsync(DateTime baslangicUtc, DateTime bitisUtc, DateOnly bugun, CancellationToken iptal = default);
}
