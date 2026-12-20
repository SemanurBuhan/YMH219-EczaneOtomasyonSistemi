using Liganta.Core.Arayuzler;
using Liganta.Core.Sms;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class SmsMesajRepository : ISmsMesajRepository
{
    private readonly LigantaDbContext _baglam;

    public SmsMesajRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task EkleAsync(SmsMesaji mesaj, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(mesaj);
        await _baglam.SmsMesajlari.AddAsync(mesaj, iptal);
    }

    public Task GuncelleAsync(SmsMesaji mesaj, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(mesaj);
        _baglam.IzlenmiyorsaGuncelle(mesaj);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<SmsMesaji>> SonMesajlariGetirAsync(int enFazla, CancellationToken iptal = default) =>
        await _baglam.SmsMesajlari.AsNoTracking().OrderByDescending(m => m.OlusturmaZamani).Take(Math.Max(1, enFazla)).ToListAsync(iptal);

    public Task<int> KaydetAsync(CancellationToken iptal = default) => _baglam.SaveChangesAsync(iptal);
}
