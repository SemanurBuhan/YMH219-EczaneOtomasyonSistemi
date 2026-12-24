using Liganta.Core.Stok;
using Liganta.Core.StokDosyasi;
using Liganta.Core.Urunler;

namespace Liganta.Core.Arayuzler;

public interface IStokDosyasiRepository
{
    Task<StokDosyasiMevcutKayitlar> MevcutlariGetirAsync(CancellationToken iptal = default);

    Task KaydetAsync(StokDosyasiKayitlari kayitlar, CancellationToken iptal = default);
}

public sealed record KayitliUrun(Guid Id, string Ad, bool IlacMi);

public sealed record StokDosyasiMevcutKayitlar(
    IReadOnlyDictionary<string, KayitliUrun> Urunler,
    IReadOnlySet<(Guid UrunId, string PartiNo, DateOnly SonKullanmaTarihi)> Partiler,
    IReadOnlySet<(string Gtin, string SeriNo)> Kutular);

public sealed record StokDosyasiKayitlari(
    IReadOnlyList<Urun> Urunler,
    IReadOnlyList<StokPartisi> Partiler,
    IReadOnlyList<KarekodKutu> Kutular,
    IReadOnlyList<StokHareketi> Hareketler);
