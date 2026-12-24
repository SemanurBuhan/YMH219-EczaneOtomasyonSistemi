using Liganta.Core.AnaSayfa;

namespace Liganta.Core.Arayuzler;

public interface IBaslangicDurumuRepository
{
    Task<BaslangicDurumu> DurumGetirAsync(CancellationToken iptal = default);
}
