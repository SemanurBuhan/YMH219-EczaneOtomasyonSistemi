using Liganta.Core.Siparisler;

namespace Liganta.Core.Arayuzler;

public interface ISiparisOnerisiServisi
{
    Task<IReadOnlyList<SiparisOnerisi>> OnerileriGetirAsync(int hedefGun, bool yalnizcaGerekenler = true, CancellationToken iptal = default);
}
