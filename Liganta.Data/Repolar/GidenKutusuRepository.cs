using Liganta.Core.Arayuzler;
using Liganta.Core.GidenKutusu;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class GidenKutusuRepository : IGidenKutusuRepository
{
    private readonly LigantaDbContext _baglam;

    public GidenKutusuRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task<IReadOnlyList<GidenMesaj>> BekleyenleriGetirAsync(int enFazla = 50, CancellationToken iptal = default) =>
        await _baglam.GidenMesajlar
            .Where(m => m.Durum == GidenMesajDurumu.Bekliyor)
            .OrderBy(m => m.OlusturmaZamani)
            .ThenBy(m => m.Id)
            .Take(enFazla)
            .ToListAsync(iptal);

    public Task<int> BekleyenSayisiAsync(CancellationToken iptal = default) =>
        _baglam.GidenMesajlar.CountAsync(m => m.Durum == GidenMesajDurumu.Bekliyor, iptal);

    public Task<GidenMesaj?> KayitIcinGetirAsync(Guid ilgiliKayitId, CancellationToken iptal = default) =>
        _baglam.GidenMesajlar
            .Where(m => m.IlgiliKayitId == ilgiliKayitId)
            .OrderByDescending(m => m.OlusturmaZamani)
            .FirstOrDefaultAsync(iptal);

    public async Task EkleAsync(GidenMesaj mesaj, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(mesaj);
        await _baglam.GidenMesajlar.AddAsync(mesaj, iptal);
    }

    public Task GuncelleAsync(GidenMesaj mesaj, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(mesaj);
        _baglam.IzlenmiyorsaGuncelle(mesaj);
        return Task.CompletedTask;
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default) => _baglam.CakismayiCevirerekKaydetAsync(iptal);
}
