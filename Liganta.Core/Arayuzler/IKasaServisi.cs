using Liganta.Core.Kasalar;
using Liganta.Core.Satislar;

namespace Liganta.Core.Arayuzler;

public interface IKasaServisi
{
    Task<KasaOturumu?> AcikKasaGetirAsync(CancellationToken iptal = default);

    Task<KasaOturumu> KasaAcAsync(decimal acilisNakdi, CancellationToken iptal = default);

    Task<KasaHareketi> MasrafEkleAsync(decimal tutar, string aciklama, CancellationToken iptal = default);

    Task<KasaHareketi> ParaCekAsync(decimal tutar, string? aciklama = null, CancellationToken iptal = default);

    Task<KasaHareketi> ParaYatirAsync(decimal tutar, string? aciklama = null, CancellationToken iptal = default);

    Task<KasaHareketi> TahsilatEkleAsync(OdemeTipi tip, decimal tutar, string? aciklama = null, Guid? cariHesapId = null, CancellationToken iptal = default);

    Task<GunSonuOzeti?> GunSonuOzetiGetirAsync(CancellationToken iptal = default);

    Task<GunSonuOzeti> GunSonuYapAsync(decimal sayilanNakit, decimal? posToplami = null, string? aciklama = null, CancellationToken iptal = default);

    Task<IReadOnlyList<GunSonuOzeti>> GecmisGunleriGetirAsync(DateOnly baslangic, DateOnly bitis, CancellationToken iptal = default);
}
