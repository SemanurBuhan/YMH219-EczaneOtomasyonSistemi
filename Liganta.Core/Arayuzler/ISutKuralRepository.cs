using Liganta.Core.Sut;

namespace Liganta.Core.Arayuzler;

public interface ISutKuralRepository
{
    Task<IReadOnlyList<SutKurali>> TarihteGecerliKurallariGetirAsync(DateOnly tarih, CancellationToken iptal = default);
}
