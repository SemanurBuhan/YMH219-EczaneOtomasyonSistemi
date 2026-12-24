using Liganta.Core.AnaSayfa;
using Liganta.Core.Arayuzler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public sealed class BaslangicDurumuRepository : IBaslangicDurumuRepository
{
    private readonly LigantaDbContext _baglam;

    public BaslangicDurumuRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task<BaslangicDurumu> DurumGetirAsync(CancellationToken iptal = default) => new(
        await _baglam.StokPartileri.AnyAsync(iptal),
        await _baglam.Kullanicilar.CountAsync(k => k.Aktif, iptal) > 1,
        await _baglam.KasaOturumlari.AnyAsync(iptal),
        await _baglam.Satislar.AnyAsync(iptal));
}
