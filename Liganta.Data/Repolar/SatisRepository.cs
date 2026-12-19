using Liganta.Core.Arayuzler;
using Liganta.Core.Satislar;
using Liganta.Core.Zaman;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class SatisRepository : ISatisRepository
{
    private readonly LigantaDbContext _baglam;

    public SatisRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    private IQueryable<Satis> TumGrafla => _baglam.Satislar
        .Include(s => s.Kalemler)
        .Include(s => s.Odemeler)
        .AsSplitQuery();

    public Task<Satis?> GetirAsync(Guid satisId, CancellationToken iptal = default) =>
        TumGrafla.FirstOrDefaultAsync(s => s.Id == satisId, iptal);

    public async Task<IReadOnlyList<Satis>> AcikSatislariGetirAsync(Guid? kullaniciId = null, CancellationToken iptal = default)
    {
        var sorgu = TumGrafla.Where(s => s.Durum == SatisDurumu.Acik);
        if (kullaniciId is { } id)
        {
            sorgu = sorgu.Where(s => s.KullaniciId == id);
        }
        return await sorgu
            .OrderBy(s => s.SonIslemZamani)
            .ToListAsync(iptal);
    }

    public Task<int> GunlukSatisSayisiAsync(DateOnly gun, CancellationToken iptal = default)
    {
        var baslangic = TurkiyeSaati.GunBaslangiciUtc(gun);
        var bitis = TurkiyeSaati.GunBaslangiciUtc(gun.AddDays(1));
        return _baglam.Satislar.CountAsync(s => s.Tarih >= baslangic && s.Tarih < bitis, iptal);
    }

    public async Task EkleAsync(Satis satis, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(satis);
        await _baglam.Satislar.AddAsync(satis, iptal);
    }

    public Task GuncelleAsync(Satis satis, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(satis);
        if (_baglam.Entry(satis).State == EntityState.Detached)
        {
            throw new InvalidOperationException($"{satis.SatisNo} numaralı satış bu bağlamda yüklenmemiş. Satışı önce GetirAsync ile yükleyip sonra değiştirin.");
        }
        return Task.CompletedTask;
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default) => _baglam.CakismayiCevirerekKaydetAsync(iptal);
}
