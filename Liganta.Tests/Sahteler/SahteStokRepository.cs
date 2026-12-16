using Liganta.Core.Arayuzler;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;

namespace Liganta.Tests.Sahteler;

public sealed class SahteStokRepository : IStokRepository
{
    public List<StokPartisi> Partiler { get; } = [];

    public List<KarekodKutu> Kutular { get; } = [];

    public List<StokHareketi> Hareketler { get; } = [];

    public int KaydetSayisi { get; private set; }

    public Task<StokPartisi?> PartiGetirAsync(Guid partiId, CancellationToken iptal = default)
        => Task.FromResult(Partiler.FirstOrDefault(p => p.Id == partiId));

    public Task<StokPartisi?> PartiBulAsync(Guid urunId, string partiNo, DateOnly sonKullanmaTarihi, CancellationToken iptal = default)
        => Task.FromResult(Partiler.FirstOrDefault(p => p.UrunId == urunId && p.PartiNo == partiNo && p.SonKullanmaTarihi == sonKullanmaTarihi));

    public Task<IReadOnlyList<StokPartisi>> UrununPartileriniGetirAsync(Guid urunId, bool sadeceStoktaOlanlar = true, CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<StokPartisi>>(Partiler
            .Where(p => p.UrunId == urunId && (!sadeceStoktaOlanlar || p.Miktar > 0))
            .ToList());

    public Task<IReadOnlyList<StokPartisi>> MiadiYaklasanPartileriGetirAsync(DateOnly sonTarih, CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<StokPartisi>>(Partiler.Where(p => p.SonKullanmaTarihi <= sonTarih).ToList());

    public Task PartiEkleAsync(StokPartisi parti, CancellationToken iptal = default)
    {
        Partiler.Add(parti);
        return Task.CompletedTask;
    }

    public Task PartiGuncelleAsync(StokPartisi parti, CancellationToken iptal = default) => Task.CompletedTask;

    public Task<KarekodKutu?> KutuBulAsync(Barkod gtin, string seriNo, CancellationToken iptal = default)
        => Task.FromResult(Kutular.FirstOrDefault(k => k.Gtin.Gtin14 == gtin.Gtin14 && k.SeriNo == seriNo));

    public Task<IReadOnlyList<KarekodKutu>> PartininKutulariniGetirAsync(Guid partiId, CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<KarekodKutu>>(Kutular.Where(k => k.StokPartisiId == partiId).ToList());

    public Task KutuEkleAsync(KarekodKutu kutu, CancellationToken iptal = default)
    {
        Kutular.Add(kutu);
        return Task.CompletedTask;
    }

    public Task KutuGuncelleAsync(KarekodKutu kutu, CancellationToken iptal = default) => Task.CompletedTask;

    public Task HareketEkleAsync(StokHareketi hareket, CancellationToken iptal = default)
    {
        Hareketler.Add(hareket);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<StokHareketi>> HareketleriGetirAsync(Guid urunId, DateTime? baslangic = null, DateTime? bitis = null, CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<StokHareketi>>(Hareketler
            .Where(h => h.UrunId == urunId && (baslangic is null || h.Tarih >= baslangic) && (bitis is null || h.Tarih <= bitis))
            .ToList());

    public Task<int> UrununToplamMiktariniGetirAsync(Guid urunId, CancellationToken iptal = default)
        => Task.FromResult(Partiler.Where(p => p.UrunId == urunId).Sum(p => p.Miktar));

    public Task<IReadOnlyDictionary<Guid, int>> UrunlerinToplamMiktarlariniGetirAsync(CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyDictionary<Guid, int>>(Partiler
            .GroupBy(p => p.UrunId)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Miktar)));

    public Task<int> KaydetAsync(CancellationToken iptal = default)
    {
        KaydetSayisi++;
        return Task.FromResult(0);
    }
}
