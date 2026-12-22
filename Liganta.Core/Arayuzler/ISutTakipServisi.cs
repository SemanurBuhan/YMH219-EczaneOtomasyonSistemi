using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;

namespace Liganta.Core.Arayuzler;

public interface ISutTakipServisi
{
    Task<SutTaramaSonucu> TaraAsync(CancellationToken iptal = default);

    Task<SutTakipOzeti> OzetGetirAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<SutKurali>> KurallariGetirAsync(CancellationToken iptal = default);

    Task OnaylaAsync(Guid duyuruId, CancellationToken iptal = default);

    Task ReddetAsync(Guid duyuruId, string neden, CancellationToken iptal = default);
}
