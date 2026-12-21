using Liganta.Core.Receteler;

namespace Liganta.Core.Arayuzler;

public interface IReceteRepository
{
    Task<Recete?> GetirAsync(Guid receteId, CancellationToken iptal = default);

    Task<Recete?> EReceteNoIleBulAsync(string eReceteNo, CancellationToken iptal = default);

    Task<IReadOnlyList<Recete>> HastaninReceteleriAsync(Guid hastaId, DateTime kayitBaslangiciUtc, CancellationToken iptal = default);

    Task<IReadOnlyList<Recete>> DurumaGoreGetirAsync(ReceteDurumu durum, int enFazla = 200, CancellationToken iptal = default);

    Task<Rapor?> RaporBulAsync(Guid hastaId, string raporNo, CancellationToken iptal = default);

    Task<IReadOnlyList<Rapor>> RaporlariGetirAsync(IReadOnlyCollection<Guid> raporIdleri, CancellationToken iptal = default);

    Task EkleAsync(Recete recete, CancellationToken iptal = default);

    Task RaporEkleAsync(Rapor rapor, CancellationToken iptal = default);

    Task GuncelleAsync(Recete recete, CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
