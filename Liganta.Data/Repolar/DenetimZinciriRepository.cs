using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public sealed class DenetimZinciriRepository : IDenetimZinciriRepository
{
    private readonly LigantaDbContext _baglam;

    public DenetimZinciriRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task<IReadOnlyList<DenetimKaydi>> SiraylaGetirAsync(CancellationToken iptal = default) =>
        await _baglam.DenetimKayitlari.AsNoTracking().OrderBy(d => d.Sira).ToListAsync(iptal);

    public Task<DenetimKaydi?> IlkKaydiGetirAsync(CancellationToken iptal = default) =>
        _baglam.DenetimKayitlari.AsNoTracking().OrderBy(d => d.Sira).FirstOrDefaultAsync(iptal);

    public Task<DenetimKaydi?> SonKaydiGetirAsync(CancellationToken iptal = default) =>
        _baglam.DenetimKayitlari.AsNoTracking().OrderByDescending(d => d.Sira).FirstOrDefaultAsync(iptal);
}
