using Liganta.Core.Its;

namespace Liganta.Core.Arayuzler;

public interface IDeaktivasyonServisi
{
    Task<DeaktivasyonAdayi> KutuBulAsync(string karekodYaDaSeriNo, CancellationToken iptal = default);

    Task DeaktiveEtAsync(Guid kutuId, DeaktivasyonNedeni neden, string? aciklama, CancellationToken iptal = default);

    Task<IReadOnlyList<DeaktivasyonSatiri>> ListeleAsync(CancellationToken iptal = default);
}
