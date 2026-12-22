using Liganta.Core.Arayuzler;
using Liganta.Core.Sut;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class SutKuralRepository : ISutKuralRepository
{
    private readonly LigantaDbContext _baglam;

    public SutKuralRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task<IReadOnlyList<SutKurali>> TarihteGecerliKurallariGetirAsync(DateOnly tarih, CancellationToken iptal = default) =>
        await _baglam.SutKurallari.AsNoTracking()
            .Where(k => k.OnayZamani != null && k.GecerlilikBaslangic <= tarih && (k.GecerlilikBitis == null || k.GecerlilikBitis >= tarih))
            .OrderBy(k => k.Kod)
            .ToListAsync(iptal);
}
