using Liganta.Core.DisSistemler.EReceteUretimi;
using Liganta.Core.Sut;

namespace Liganta.Core.Arayuzler;

public interface IEReceteUretimKaynagi
{
    Task<IReadOnlyList<UretimIlaci>> StoktakiIlaclarAsync(DateOnly bugun, CancellationToken iptal = default);

    Task<IReadOnlyList<UretimHastasi>> HastalarAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<SutKurali>> KurallarAsync(DateOnly tarih, CancellationToken iptal = default);

    Task<IReadOnlyList<GecmisIlac>> GecmisAsync(Guid hastaId, DateOnly tarih, CancellationToken iptal = default);
}
