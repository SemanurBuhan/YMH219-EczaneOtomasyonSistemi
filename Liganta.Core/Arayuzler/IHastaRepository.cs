using Liganta.Core.Hastalar;

namespace Liganta.Core.Arayuzler;

public interface IHastaRepository
{
    Task<Hasta?> GetirAsync(Guid hastaId, CancellationToken iptal = default);

    Task<Hasta?> TcIleBulAsync(TcKimlikNo tcKimlikNo, CancellationToken iptal = default);

    Task<IReadOnlyList<Hasta>> AraAsync(string metin, int enFazla = 50, CancellationToken iptal = default);

    Task EkleAsync(Hasta hasta, CancellationToken iptal = default);

    Task GuncelleAsync(Hasta hasta, CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
