using Liganta.Core.Arayuzler;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class StokRepository : IStokRepository
{
    private readonly LigantaDbContext _baglam;

    public StokRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public Task<StokPartisi?> PartiGetirAsync(Guid partiId, CancellationToken iptal = default) =>
        _baglam.StokPartileri.FirstOrDefaultAsync(p => p.Id == partiId, iptal);

    public Task<StokPartisi?> PartiBulAsync(Guid urunId, string partiNo, DateOnly sonKullanmaTarihi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(partiNo);
        var temizPartiNo = partiNo.Trim();
        return _baglam.StokPartileri.FirstOrDefaultAsync(
            p => p.UrunId == urunId && p.PartiNo == temizPartiNo && p.SonKullanmaTarihi == sonKullanmaTarihi,
            iptal);
    }

    public async Task<IReadOnlyList<StokPartisi>> UrununPartileriniGetirAsync(Guid urunId, bool sadeceStoktaOlanlar = true, CancellationToken iptal = default)
    {
        var sorgu = _baglam.StokPartileri.Where(p => p.UrunId == urunId);
        if (sadeceStoktaOlanlar)
        {
            sorgu = sorgu.Where(p => p.Miktar > 0);
        }
        return await sorgu
            .OrderBy(p => p.SonKullanmaTarihi)
            .ThenBy(p => p.GirisTarihi)
            .ToListAsync(iptal);
    }

    public async Task<IReadOnlyList<StokPartisi>> MiadiYaklasanPartileriGetirAsync(DateOnly sonTarih, CancellationToken iptal = default) =>
        await _baglam.StokPartileri
            .Where(p => p.Miktar > 0 && p.SonKullanmaTarihi <= sonTarih)
            .OrderBy(p => p.SonKullanmaTarihi)
            .ToListAsync(iptal);

    public async Task PartiEkleAsync(StokPartisi parti, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(parti);
        await _baglam.StokPartileri.AddAsync(parti, iptal);
    }

    public Task PartiGuncelleAsync(StokPartisi parti, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(parti);
        _baglam.IzlenmiyorsaGuncelle(parti);
        return Task.CompletedTask;
    }

    public Task<KarekodKutu?> KutuBulAsync(Barkod gtin, string seriNo, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(gtin);
        ArgumentNullException.ThrowIfNull(seriNo);
        var temizSeriNo = seriNo.Trim();
        return _baglam.KarekodKutulari.FirstOrDefaultAsync(k => k.Gtin == gtin && k.SeriNo == temizSeriNo, iptal);
    }

    public async Task<IReadOnlyList<KarekodKutu>> PartininKutulariniGetirAsync(Guid partiId, CancellationToken iptal = default) =>
        await _baglam.KarekodKutulari
            .Where(k => k.StokPartisiId == partiId)
            .OrderBy(k => k.SeriNo)
            .ToListAsync(iptal);

    public async Task KutuEkleAsync(KarekodKutu kutu, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(kutu);
        await _baglam.KarekodKutulari.AddAsync(kutu, iptal);
    }

    public Task KutuGuncelleAsync(KarekodKutu kutu, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(kutu);
        _baglam.IzlenmiyorsaGuncelle(kutu);
        return Task.CompletedTask;
    }

    public async Task HareketEkleAsync(StokHareketi hareket, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(hareket);
        await _baglam.StokHareketleri.AddAsync(hareket, iptal);
    }

    public async Task<IReadOnlyList<StokHareketi>> HareketleriGetirAsync(Guid urunId, DateTime? baslangic = null, DateTime? bitis = null, CancellationToken iptal = default)
    {
        var sorgu = _baglam.StokHareketleri.Where(h => h.UrunId == urunId);
        if (baslangic is { } ilk)
        {
            sorgu = sorgu.Where(h => h.Tarih >= ilk);
        }
        if (bitis is { } son)
        {
            sorgu = sorgu.Where(h => h.Tarih <= son);
        }
        return await sorgu.OrderBy(h => h.Tarih).ToListAsync(iptal);
    }

    public Task<int> UrununToplamMiktariniGetirAsync(Guid urunId, CancellationToken iptal = default) =>
        _baglam.StokPartileri
            .Where(p => p.UrunId == urunId)
            .SumAsync(p => p.Miktar, iptal);

    public async Task<IReadOnlyDictionary<Guid, int>> UrunlerinToplamMiktarlariniGetirAsync(CancellationToken iptal = default) =>
        await _baglam.StokPartileri
            .GroupBy(p => p.UrunId)
            .Select(g => new { UrunId = g.Key, Toplam = g.Sum(p => p.Miktar) })
            .ToDictionaryAsync(x => x.UrunId, x => x.Toplam, iptal);

    public Task<int> KaydetAsync(CancellationToken iptal = default) => _baglam.SaveChangesAsync(iptal);
}
