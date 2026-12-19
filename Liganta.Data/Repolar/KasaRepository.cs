using Liganta.Core.Arayuzler;
using Liganta.Core.Kasalar;
using Liganta.Core.Zaman;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class KasaRepository : IKasaRepository
{
    private readonly LigantaDbContext _baglam;

    public KasaRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    private IQueryable<KasaOturumu> Hareketleriyle => _baglam.KasaOturumlari.Include(o => o.Hareketler);

    public Task<KasaOturumu?> AcikOturumGetirAsync(CancellationToken iptal = default) =>
        Hareketleriyle.FirstOrDefaultAsync(o => o.KapanisZamani == null, iptal);

    public Task<KasaOturumu?> GetirAsync(Guid kasaOturumuId, CancellationToken iptal = default) =>
        Hareketleriyle.FirstOrDefaultAsync(o => o.Id == kasaOturumuId, iptal);

    public async Task<IReadOnlyList<KasaOturumu>> OturumlariGetirAsync(DateOnly baslangic, DateOnly bitis, CancellationToken iptal = default)
    {
        var ilk = TurkiyeSaati.GunBaslangiciUtc(baslangic);
        var son = TurkiyeSaati.GunBaslangiciUtc(bitis.AddDays(1));
        return await Hareketleriyle
            .AsNoTracking()
            .AsSplitQuery()
            .Where(o => o.AcilisZamani >= ilk && o.AcilisZamani < son)
            .OrderBy(o => o.AcilisZamani)
            .ToListAsync(iptal);
    }

    public async Task EkleAsync(KasaOturumu oturum, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(oturum);
        await _baglam.KasaOturumlari.AddAsync(oturum, iptal);
    }

    public Task GuncelleAsync(KasaOturumu oturum, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(oturum);
        if (_baglam.Entry(oturum).State == EntityState.Detached)
        {
            throw new InvalidOperationException("Kasa günü bu bağlamda yüklenmemiş. Kasayı önce AcikOturumGetirAsync ya da GetirAsync ile yükleyip sonra değiştirin.");
        }
        return Task.CompletedTask;
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default) => _baglam.CakismayiCevirerekKaydetAsync(iptal);
}
