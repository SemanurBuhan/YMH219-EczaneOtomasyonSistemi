using Liganta.Core.Arayuzler;
using Liganta.Core.Raporlar;
using Liganta.Core.Satislar;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public sealed class RaporRepository : IRaporRepository
{
    private readonly LigantaDbContext _baglam;

    public RaporRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task<IReadOnlyList<SatisRaporKaydi>> TamamlananSatislariGetirAsync(DateTime baslangicUtc, DateTime bitisUtc, CancellationToken iptal = default)
    {
        var satislar = await Tamamlananlar(baslangicUtc, bitisUtc)
            .Select(s => new { s.Id, s.Tarih, Receteli = s.ReceteId != null, s.Toplam })
            .ToListAsync(iptal);
        var kimlikler = Tamamlananlar(baslangicUtc, bitisUtc).Select(s => s.Id);
        var odemeler = (await _baglam.Odemeler.AsNoTracking()
                .Where(o => kimlikler.Contains(o.SatisId))
                .Select(o => new { o.SatisId, o.OdemeTipi, o.Tutar })
                .ToListAsync(iptal))
            .ToLookup(o => o.SatisId);
        return satislar.Select(s =>
        {
            decimal Topla(OdemeTipi tip) => odemeler[s.Id].Where(o => o.OdemeTipi == tip).Sum(o => o.Tutar);
            return new SatisRaporKaydi(s.Tarih, s.Receteli, s.Toplam, Topla(OdemeTipi.Nakit), Topla(OdemeTipi.Kart), Topla(OdemeTipi.Veresiye), Topla(OdemeTipi.Kurum));
        }).ToList();
    }

    public async Task<IReadOnlyList<CokSatanUrun>> EnCokSatanlariGetirAsync(DateTime baslangicUtc, DateTime bitisUtc, int enFazla, CancellationToken iptal = default)
    {
        var satislar = Tamamlananlar(baslangicUtc, bitisUtc).Select(s => s.Id);
        var satirlar = await _baglam.SatisKalemleri.AsNoTracking()
            .Where(k => satislar.Contains(k.SatisId))
            .GroupBy(k => k.UrunAdi)
            .Select(g => new { Ad = g.Key, Adet = g.Sum(k => k.Miktar), Tutar = g.Sum(k => k.Miktar * k.BirimFiyat) })
            .OrderByDescending(x => x.Adet)
            .ThenBy(x => x.Ad)
            .Take(enFazla)
            .ToListAsync(iptal);
        return satirlar.Select(x => new CokSatanUrun(x.Ad, x.Adet, x.Tutar)).ToList();
    }

    private IQueryable<Satis> Tamamlananlar(DateTime baslangicUtc, DateTime bitisUtc) =>
        _baglam.Satislar.AsNoTracking().Where(s => s.Durum == SatisDurumu.Tamamlandi && s.Tarih >= baslangicUtc && s.Tarih < bitisUtc);
}
