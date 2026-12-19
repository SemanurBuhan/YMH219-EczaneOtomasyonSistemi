using Liganta.Core.Kasalar;

namespace Liganta.Core.Arayuzler;

public interface IKasaRepository
{
    Task<KasaOturumu?> AcikOturumGetirAsync(CancellationToken iptal = default);

    Task<KasaOturumu?> GetirAsync(Guid kasaOturumuId, CancellationToken iptal = default);

    Task<IReadOnlyList<KasaOturumu>> OturumlariGetirAsync(DateOnly baslangic, DateOnly bitis, CancellationToken iptal = default);

    Task EkleAsync(KasaOturumu oturum, CancellationToken iptal = default);

    Task GuncelleAsync(KasaOturumu oturum, CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
