using Liganta.Core.Arayuzler;
using Liganta.Core.Receteler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class ReceteRepository : IReceteRepository
{
    private readonly LigantaDbContext _baglam;

    public ReceteRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    private IQueryable<Recete> Tam => _baglam.Receteler
        .Include(r => r.Kalemler)
        .ThenInclude(k => k.Kutular)
        .AsSplitQuery();

    public Task<Recete?> GetirAsync(Guid receteId, CancellationToken iptal = default) =>
        Tam.FirstOrDefaultAsync(r => r.Id == receteId, iptal);

    public Task<Recete?> EReceteNoIleBulAsync(string eReceteNo, CancellationToken iptal = default)
    {
        var no = Recete.EReceteNoDogrula(eReceteNo);
        return Tam.FirstOrDefaultAsync(r => r.EReceteNo == no, iptal);
    }

    public async Task<IReadOnlyList<Recete>> HastaninReceteleriAsync(Guid hastaId, DateTime kayitBaslangiciUtc, CancellationToken iptal = default) =>
        await Tam.Where(r => r.HastaId == hastaId && r.KayitZamani >= kayitBaslangiciUtc)
            .OrderBy(r => r.KayitZamani)
            .ToListAsync(iptal);

    public async Task<IReadOnlyList<Recete>> DurumaGoreGetirAsync(ReceteDurumu durum, int enFazla = 200, CancellationToken iptal = default) =>
        await Tam.Where(r => r.Durum == durum)
            .OrderByDescending(r => r.SonIslemZamani)
            .Take(enFazla)
            .ToListAsync(iptal);

    public Task<Rapor?> RaporBulAsync(Guid hastaId, string raporNo, CancellationToken iptal = default)
    {
        var no = (raporNo ?? string.Empty).Trim();
        return _baglam.Raporlar.FirstOrDefaultAsync(r => r.HastaId == hastaId && r.RaporNo == no, iptal);
    }

    public async Task<IReadOnlyList<Rapor>> RaporlariGetirAsync(IReadOnlyCollection<Guid> raporIdleri, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(raporIdleri);
        if (raporIdleri.Count == 0)
        {
            return [];
        }
        var idler = raporIdleri.Distinct().ToList();
        return await _baglam.Raporlar.Where(r => idler.Contains(r.Id)).ToListAsync(iptal);
    }

    public async Task EkleAsync(Recete recete, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(recete);
        await _baglam.Receteler.AddAsync(recete, iptal);
    }

    public async Task RaporEkleAsync(Rapor rapor, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(rapor);
        await _baglam.Raporlar.AddAsync(rapor, iptal);
    }

    public Task GuncelleAsync(Recete recete, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(recete);
        _baglam.IzlenmiyorsaGuncelle(recete);
        return Task.CompletedTask;
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default) => _baglam.CakismayiCevirerekKaydetAsync(iptal);
}
