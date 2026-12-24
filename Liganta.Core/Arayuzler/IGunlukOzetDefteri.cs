using Liganta.Core.Denetim;

namespace Liganta.Core.Arayuzler;

public interface IGunlukOzetDefteri
{
    Task EkleAsync(GunlukOzet ozet, CancellationToken iptal = default);

    Task<IReadOnlyList<GunlukOzet>> OkuAsync(CancellationToken iptal = default);
}
