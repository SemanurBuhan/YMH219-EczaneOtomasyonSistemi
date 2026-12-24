using Liganta.Core.Denetim;

namespace Liganta.Core.Arayuzler;

public interface IDenetimZinciriRepository
{
    Task<IReadOnlyList<DenetimKaydi>> SiraylaGetirAsync(CancellationToken iptal = default);

    Task<DenetimKaydi?> IlkKaydiGetirAsync(CancellationToken iptal = default);

    Task<DenetimKaydi?> SonKaydiGetirAsync(CancellationToken iptal = default);
}
