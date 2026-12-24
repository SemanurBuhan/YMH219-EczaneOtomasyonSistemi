using Liganta.Core.Satislar;

namespace Liganta.Core.Arayuzler;

public interface ISatisServisi
{
    Task<Satis> YeniSatisBaslatAsync(Guid? hastaId = null, CancellationToken iptal = default);

    Task<Satis> ReceteliSatisBaslatAsync(Guid hastaId, Guid receteId, CancellationToken iptal = default);

    Task<Satis> HastaAtaAsync(Guid satisId, Guid? hastaId, CancellationToken iptal = default);

    Task<Satis> GetirAsync(Guid satisId, CancellationToken iptal = default);

    Task<IReadOnlyList<Satis>> AcikSatislariGetirAsync(CancellationToken iptal = default);

    Task<SatisKalemi> UrunEkleAsync(Guid satisId, Guid urunId, int miktar = 1, CancellationToken iptal = default);

    Task<SatisKalemi> KarekodlaEkleAsync(Guid satisId, string hamKarekod, CancellationToken iptal = default);

    Task KalemMiktariDegistirAsync(Guid satisId, Guid kalemId, int yeniMiktar, CancellationToken iptal = default);

    Task KalemCikarAsync(Guid satisId, Guid kalemId, CancellationToken iptal = default);

    Task<OdemeSonucu> OdemeAlAsync(Guid satisId, OdemeTipi tip, decimal tutar, CancellationToken iptal = default);

    Task<Satis> TamamlaAsync(Guid satisId, CancellationToken iptal = default);

    Task IptalEtAsync(Guid satisId, CancellationToken iptal = default);
}
