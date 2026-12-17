using Liganta.Core.Denetim;

namespace Liganta.Core.Arayuzler;

public interface IDenetimKaydiRepository
{
    Task EkleAsync(DenetimKaydi kayit, CancellationToken iptal = default);

    Task<IReadOnlyList<DenetimKaydi>> ListeleAsync(DenetimFiltresi filtre, CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
