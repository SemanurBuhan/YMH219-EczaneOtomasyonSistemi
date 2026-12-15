using Liganta.Core.Stok;
using Liganta.Core.Urunler;

namespace Liganta.Core.Arayuzler;

public interface IStokRepository
{
    Task<StokPartisi?> PartiGetirAsync(Guid partiId, CancellationToken iptal = default);

    Task<StokPartisi?> PartiBulAsync(Guid urunId, string partiNo, DateOnly sonKullanmaTarihi, CancellationToken iptal = default);

    Task<IReadOnlyList<StokPartisi>> UrununPartileriniGetirAsync(Guid urunId, bool sadeceStoktaOlanlar = true, CancellationToken iptal = default);

    Task<IReadOnlyList<StokPartisi>> MiadiYaklasanPartileriGetirAsync(DateOnly sonTarih, CancellationToken iptal = default);

    Task PartiEkleAsync(StokPartisi parti, CancellationToken iptal = default);

    Task PartiGuncelleAsync(StokPartisi parti, CancellationToken iptal = default);

    Task<KarekodKutu?> KutuBulAsync(Barkod gtin, string seriNo, CancellationToken iptal = default);

    Task<IReadOnlyList<KarekodKutu>> PartininKutulariniGetirAsync(Guid partiId, CancellationToken iptal = default);

    Task KutuEkleAsync(KarekodKutu kutu, CancellationToken iptal = default);

    Task KutuGuncelleAsync(KarekodKutu kutu, CancellationToken iptal = default);

    Task HareketEkleAsync(StokHareketi hareket, CancellationToken iptal = default);

    Task<IReadOnlyList<StokHareketi>> HareketleriGetirAsync(Guid urunId, DateTime? baslangic = null, DateTime? bitis = null, CancellationToken iptal = default);

    Task<int> UrununToplamMiktariniGetirAsync(Guid urunId, CancellationToken iptal = default);

    Task<IReadOnlyDictionary<Guid, int>> UrunlerinToplamMiktarlariniGetirAsync(CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
