using Liganta.Core.Its;

namespace Liganta.Core.Arayuzler;

public interface IItsSimulatorDeposu
{
    Task<IReadOnlyList<ItsKutuKaydi>> KutulariGetirAsync(CancellationToken iptal = default);

    Task YazAsync(ItsKutuKaydi kayit, CancellationToken iptal = default);
}
