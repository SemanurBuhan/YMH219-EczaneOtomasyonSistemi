using Liganta.Core.GidenKutusu;

namespace Liganta.Core.Arayuzler;

public interface IGidenKutusuRepository
{
    Task<IReadOnlyList<GidenMesaj>> BekleyenleriGetirAsync(int enFazla = 50, CancellationToken iptal = default);

    Task<int> BekleyenSayisiAsync(CancellationToken iptal = default);

    Task<GidenMesaj?> KayitIcinGetirAsync(Guid ilgiliKayitId, CancellationToken iptal = default);

    Task EkleAsync(GidenMesaj mesaj, CancellationToken iptal = default);

    Task GuncelleAsync(GidenMesaj mesaj, CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
