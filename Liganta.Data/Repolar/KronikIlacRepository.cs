using Liganta.Core.Arayuzler;
using Liganta.Core.Hastalar;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class KronikIlacRepository : IKronikIlacRepository
{
    private readonly LigantaDbContext _baglam;

    public KronikIlacRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public Task<KronikIlac?> GetirAsync(Guid id, CancellationToken iptal = default) =>
        _baglam.KronikIlaclar.FirstOrDefaultAsync(i => i.Id == id, iptal);

    public async Task<IReadOnlyList<KronikIlac>> HastaninIlaclariniGetirAsync(Guid hastaId, CancellationToken iptal = default) =>
        await _baglam.KronikIlaclar.Where(i => i.HastaId == hastaId).ToListAsync(iptal);

    public async Task<IReadOnlyList<KronikIlac>> AktifleriGetirAsync(CancellationToken iptal = default) =>
        await _baglam.KronikIlaclar.AsNoTracking().Where(i => i.Aktif).ToListAsync(iptal);

    public async Task EkleAsync(KronikIlac ilac, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(ilac);
        await _baglam.KronikIlaclar.AddAsync(ilac, iptal);
    }

    public Task GuncelleAsync(KronikIlac ilac, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(ilac);
        _baglam.IzlenmiyorsaGuncelle(ilac);
        return Task.CompletedTask;
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default) => _baglam.CakismayiCevirerekKaydetAsync(iptal);
}
