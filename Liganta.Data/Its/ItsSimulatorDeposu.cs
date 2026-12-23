using Liganta.Core.Arayuzler;
using Liganta.Core.Its;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Its;

public sealed class ItsSimulatorDeposu : IItsSimulatorDeposu
{
    private readonly IDbContextFactory<LigantaDbContext> _baglamlar;

    public ItsSimulatorDeposu(IDbContextFactory<LigantaDbContext> baglamlar)
    {
        ArgumentNullException.ThrowIfNull(baglamlar);
        _baglamlar = baglamlar;
    }

    public async Task<IReadOnlyList<ItsKutuKaydi>> KutulariGetirAsync(CancellationToken iptal = default)
    {
        await using var baglam = await _baglamlar.CreateDbContextAsync(iptal);
        return await baglam.ItsSimulatorKutulari
            .Select(k => new ItsKutuKaydi(k.Gtin, k.SeriNo, k.PartiNo, k.SonKullanmaTarihi, k.Durum))
            .ToListAsync(iptal);
    }

    public async Task YazAsync(ItsKutuKaydi kayit, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(kayit);
        await using var baglam = await _baglamlar.CreateDbContextAsync(iptal);
        var guncellenen = await baglam.ItsSimulatorKutulari
            .Where(k => k.Gtin == kayit.Gtin && k.SeriNo == kayit.SeriNo)
            .ExecuteUpdateAsync(k => k.SetProperty(x => x.Durum, kayit.Durum), iptal);
        if (guncellenen == 0)
        {
            baglam.ItsSimulatorKutulari.Add(new ItsSimulatorKutusu(kayit));
            await baglam.SaveChangesAsync(iptal);
        }
    }
}
