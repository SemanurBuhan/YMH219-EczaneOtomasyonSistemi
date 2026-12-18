using Liganta.Core.Urunler;

namespace Liganta.Core.Arayuzler;

public interface IUrunRepository
{
    Task<Urun?> GetirAsync(Guid id, CancellationToken iptal = default);

    Task<IReadOnlyDictionary<Guid, string>> AdlariGetirAsync(IReadOnlyCollection<Guid> idler, CancellationToken iptal = default);

    Task<Urun?> BarkodlaBulAsync(Barkod barkod, CancellationToken iptal = default);

    Task<IReadOnlyList<Urun>> AdaGoreAraAsync(string arananMetin, int enFazla = 50, CancellationToken iptal = default);

    Task<IReadOnlyList<Urun>> ListeleAsync(bool sadeceAktifler = true, CancellationToken iptal = default);

    Task EkleAsync(Urun urun, CancellationToken iptal = default);

    Task GuncelleAsync(Urun urun, CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
