using Liganta.Core.Raporlar;

namespace Liganta.Core.Arayuzler;

public interface IRaporServisi
{
    Task<IReadOnlyList<GunlukSatisOzeti>> GunlukSatislariGetirAsync(int gunSayisi, CancellationToken iptal = default);

    Task<IReadOnlyList<CokSatanUrun>> EnCokSatanlariGetirAsync(int gunSayisi, CancellationToken iptal = default);
}
