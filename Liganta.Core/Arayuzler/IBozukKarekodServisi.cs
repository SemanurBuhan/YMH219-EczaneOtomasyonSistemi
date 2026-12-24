using Liganta.Core.Its;
using Liganta.Core.Urunler;

namespace Liganta.Core.Arayuzler;

public interface IBozukKarekodServisi
{
    Task<IReadOnlyList<Urun>> UrunAraAsync(string barkodYaDaAd, CancellationToken iptal = default);

    Task EkleAsync(BozukKarekodGirdisi girdi, CancellationToken iptal = default);

    Task IlerletAsync(Guid kayitId, BozukKarekodDurumu gorulenDurum, CancellationToken iptal = default);

    Task<IReadOnlyList<BozukKarekodSatiri>> ListeleAsync(CancellationToken iptal = default);
}
