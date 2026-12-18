using Liganta.Core.Kimlik;

namespace Liganta.Core.Arayuzler;

public interface IGirisEkraniServisi
{
    Task<GirisEkraniBilgisi> BilgiGetirAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<GirisKutucugu>> KutucuklariGetirAsync(CancellationToken iptal = default);
}
