using Liganta.Core.Raporlar;

namespace Liganta.Core.Arayuzler;

public interface IRaporRepository
{
    Task<IReadOnlyList<SatisRaporKaydi>> TamamlananSatislariGetirAsync(DateTime baslangicUtc, DateTime bitisUtc, CancellationToken iptal = default);

    Task<IReadOnlyList<CokSatanUrun>> EnCokSatanlariGetirAsync(DateTime baslangicUtc, DateTime bitisUtc, int enFazla, CancellationToken iptal = default);
}
