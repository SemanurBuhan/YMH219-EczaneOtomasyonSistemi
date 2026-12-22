using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;

namespace Liganta.Core.Arayuzler;

public interface ISutTakipRepository
{
    Task<bool> KaynakNoVarMiAsync(string kaynakNo, CancellationToken iptal = default);

    Task<SutKurali?> SonKuraliGetirAsync(string kod, CancellationToken iptal = default);

    Task EkleAsync(SutDuyurusu duyuru, SutKurali taslak, CancellationToken iptal = default);

    Task<SutDuyurusu?> DuyuruGetirAsync(Guid id, CancellationToken iptal = default);

    Task<SutKurali?> KuralGetirAsync(Guid id, CancellationToken iptal = default);

    Task<IReadOnlyList<BekleyenSutDegisikligi>> BekleyenleriGetirAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<SutKarari>> SonKararlariGetirAsync(int adet, CancellationToken iptal = default);

    Task<IReadOnlyList<SutKurali>> KurallariGetirAsync(CancellationToken iptal = default);

    Task KaydetAsync(CancellationToken iptal = default);
}
