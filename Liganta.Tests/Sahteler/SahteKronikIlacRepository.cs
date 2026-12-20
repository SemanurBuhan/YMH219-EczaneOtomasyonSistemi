using Liganta.Core.Arayuzler;
using Liganta.Core.Hastalar;

namespace Liganta.Tests.Sahteler;

public sealed class SahteKronikIlacRepository : IKronikIlacRepository
{
    public List<KronikIlac> Ilaclar { get; } = [];

    public Task<KronikIlac?> GetirAsync(Guid id, CancellationToken iptal = default) =>
        Task.FromResult(Ilaclar.FirstOrDefault(i => i.Id == id));

    public Task<IReadOnlyList<KronikIlac>> HastaninIlaclariniGetirAsync(Guid hastaId, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<KronikIlac>>(Ilaclar.Where(i => i.HastaId == hastaId).ToList());

    public Task<IReadOnlyList<KronikIlac>> AktifleriGetirAsync(CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<KronikIlac>>(Ilaclar.Where(i => i.Aktif).ToList());

    public Task EkleAsync(KronikIlac ilac, CancellationToken iptal = default)
    {
        Ilaclar.Add(ilac);
        return Task.CompletedTask;
    }

    public Task GuncelleAsync(KronikIlac ilac, CancellationToken iptal = default) => Task.CompletedTask;

    public Task<int> KaydetAsync(CancellationToken iptal = default) => Task.FromResult(0);
}
