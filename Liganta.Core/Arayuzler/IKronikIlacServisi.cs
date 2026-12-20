using Liganta.Core.Hastalar;

namespace Liganta.Core.Arayuzler;

public interface IKronikIlacServisi
{
    Task<KronikIlac> EkleAsync(Guid hastaId, string ilacAdi, Guid? urunId, DateOnly sonAlim, int kullanimSuresiGun, DateOnly? raporBitis, CancellationToken iptal = default);

    Task<KronikIlac> YeniAlimKaydetAsync(Guid kronikIlacId, DateOnly alimTarihi, int kullanimSuresiGun, CancellationToken iptal = default);

    Task TakibiBirakAsync(Guid kronikIlacId, CancellationToken iptal = default);

    Task<IReadOnlyList<KronikIlac>> HastaninIlaclariAsync(Guid hastaId, CancellationToken iptal = default);

    Task<IReadOnlyList<KronikBitisSatiri>> BitisListesiAsync(int? esikGun = null, CancellationToken iptal = default);

    Task<int> EsikGetirAsync(CancellationToken iptal = default);

    Task EsikDegistirAsync(int gun, CancellationToken iptal = default);
}
