using Liganta.Core.Cariler;
using Liganta.Core.Satislar;

namespace Liganta.Core.Arayuzler;

public interface ICariServisi
{
    Task<CariHesapOzeti> HastaHesabiAcAsync(Guid hastaId, decimal krediLimiti = CariHesap.VarsayilanHastaKrediLimiti, CancellationToken iptal = default);

    Task<CariHesapOzeti> KurumHesabiAcAsync(string kurumAdi, decimal? krediLimiti = null, CancellationToken iptal = default);

    Task<CariHesapOzeti> HesapGetirAsync(Guid cariHesapId, CancellationToken iptal = default);

    Task<CariHesapOzeti?> HastaHesabiGetirAsync(Guid hastaId, CancellationToken iptal = default);

    Task<IReadOnlyList<CariHesapOzeti>> BorcluHesaplariGetirAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<CariHesapOzeti>> KurumHesaplariGetirAsync(CancellationToken iptal = default);

    Task<CariEkstre> EkstreGetirAsync(Guid cariHesapId, DateOnly? baslangic = null, DateOnly? bitis = null, CancellationToken iptal = default);

    Task<CariTahsilatSonucu> TahsilatAlAsync(Guid cariHesapId, OdemeTipi tip, decimal tutar, string? aciklama = null, CancellationToken iptal = default);

    Task<CariHesapOzeti> KrediLimitiDegistirAsync(Guid cariHesapId, decimal? yeniLimit, CancellationToken iptal = default);

    Task<CariHesapOzeti> PasiflestirAsync(Guid cariHesapId, CancellationToken iptal = default);

    Task<CariHesapOzeti> AktiflestirAsync(Guid cariHesapId, CancellationToken iptal = default);

    Task<VeresiyeDurumu> VeresiyeDurumuGetirAsync(Guid hastaId, CancellationToken iptal = default);
}
