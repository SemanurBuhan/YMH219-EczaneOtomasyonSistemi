using Liganta.Core.Satislar;

namespace Liganta.Core.Arayuzler;

public interface ISatisRepository
{
    Task<Satis?> GetirAsync(Guid satisId, CancellationToken iptal = default);

    Task<IReadOnlyList<Satis>> AcikSatislariGetirAsync(Guid? kullaniciId = null, CancellationToken iptal = default);

    Task<int> GunlukSatisSayisiAsync(DateOnly gun, CancellationToken iptal = default);

    Task EkleAsync(Satis satis, CancellationToken iptal = default);

    Task GuncelleAsync(Satis satis, CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
