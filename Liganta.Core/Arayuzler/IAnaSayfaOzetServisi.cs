using Liganta.Core.AnaSayfa;

namespace Liganta.Core.Arayuzler;

public interface IAnaSayfaOzetServisi
{
    Task<AnaSayfaOzeti> OzetGetirAsync(CancellationToken iptal = default);

    Task<StokOzeti> StokOzetiGetirAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<IlgilenilecekIs>> IlgilenilecekIsleriGetirAsync(CancellationToken iptal = default);
}
