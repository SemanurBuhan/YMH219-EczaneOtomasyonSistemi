using Liganta.Core.Arayuzler;
using Liganta.Core.Siparisler;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public sealed class StokHiziRepository : IStokHiziRepository
{
    private readonly LigantaDbContext _baglam;

    public StokHiziRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task<IReadOnlyList<StokHizi>> HizlariGetirAsync(DateTime baslangicUtc, DateTime bitisUtc, DateOnly bugun, CancellationToken iptal = default)
    {
        var stoklar = await _baglam.StokPartileri.AsNoTracking()
            .Where(p => p.Miktar > 0 && p.SonKullanmaTarihi >= bugun)
            .GroupBy(p => p.UrunId)
            .Select(g => new { UrunId = g.Key, Miktar = g.Sum(p => p.Miktar) })
            .ToDictionaryAsync(x => x.UrunId, x => x.Miktar, iptal);
        var satilanlar = await _baglam.StokHareketleri.AsNoTracking()
            .Where(h => h.Tur == StokHareketTuru.Satis && h.Tarih >= baslangicUtc && h.Tarih < bitisUtc)
            .GroupBy(h => h.UrunId)
            .Select(g => new { UrunId = g.Key, Miktar = g.Sum(h => h.Miktar) })
            .ToDictionaryAsync(x => x.UrunId, x => x.Miktar, iptal);
        var urunler = await _baglam.Urunler.AsNoTracking().Where(u => u.Aktif).ToListAsync(iptal);
        return urunler
            .Select(u => new StokHizi(
                u.Id,
                u.Ad,
                u.Barkod.Deger,
                u is Ilac,
                stoklar.GetValueOrDefault(u.Id),
                u.KritikStokSeviyesi,
                satilanlar.GetValueOrDefault(u.Id)))
            .ToList();
    }
}
