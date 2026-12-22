using Liganta.Core.Arayuzler;
using Liganta.Core.Sut;

namespace Liganta.Tests.Sahteler;

public sealed class SahteSutKuralRepository : ISutKuralRepository
{
    public List<SutKurali> Kurallar { get; } = [];

    public Task<IReadOnlyList<SutKurali>> TarihteGecerliKurallariGetirAsync(DateOnly tarih, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<SutKurali>>(Kurallar.Where(k => k.TarihteGecerliMi(tarih)).ToList());
}
