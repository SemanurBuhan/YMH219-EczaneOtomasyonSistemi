using Liganta.Core.Arayuzler;
using Liganta.Core.Eczane;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class EczaneBilgisiRepository : IEczaneBilgisiRepository
{
    private readonly LigantaDbContext _baglam;

    public EczaneBilgisiRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public Task<EczaneBilgisi?> GetirAsync(CancellationToken iptal = default) =>
        _baglam.EczaneBilgileri
            .OrderBy(e => e.OlusturmaTarihi)
            .FirstOrDefaultAsync(iptal);

    public async Task EkleAsync(EczaneBilgisi bilgi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(bilgi);
        await _baglam.EczaneBilgileri.AddAsync(bilgi, iptal);
    }

    public Task GuncelleAsync(EczaneBilgisi bilgi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(bilgi);
        _baglam.IzlenmiyorsaGuncelle(bilgi);
        return Task.CompletedTask;
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default) => _baglam.SaveChangesAsync(iptal);
}
