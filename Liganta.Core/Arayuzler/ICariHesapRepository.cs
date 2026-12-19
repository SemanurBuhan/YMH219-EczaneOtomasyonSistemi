using Liganta.Core.Cariler;

namespace Liganta.Core.Arayuzler;

public interface ICariHesapRepository
{
    Task<CariHesap?> GetirAsync(Guid cariHesapId, CancellationToken iptal = default);

    Task<CariHesap?> HastaninHesabiniGetirAsync(Guid hastaId, CancellationToken iptal = default);

    Task<IReadOnlyList<CariHesap>> KurumlariGetirAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<CariHesap>> BorcluHesaplariGetirAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<CariHareket>> HareketleriGetirAsync(Guid cariHesapId, DateOnly? baslangic = null, DateOnly? bitis = null, CancellationToken iptal = default);

    Task EkleAsync(CariHesap hesap, CancellationToken iptal = default);

    Task GuncelleAsync(CariHesap hesap, CancellationToken iptal = default);

    Task HareketEkleAsync(CariHareket hareket, CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
