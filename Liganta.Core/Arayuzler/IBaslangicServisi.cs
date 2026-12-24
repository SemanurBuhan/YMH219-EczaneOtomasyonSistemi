using Liganta.Core.AnaSayfa;

namespace Liganta.Core.Arayuzler;

public interface IBaslangicServisi
{
    Task<IReadOnlyList<BaslangicAdimi>> AdimlariGetirAsync(CancellationToken iptal = default);
}
