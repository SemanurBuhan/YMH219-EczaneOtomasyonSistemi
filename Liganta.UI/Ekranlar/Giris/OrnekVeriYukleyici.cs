using Liganta.Core.Zaman;
using Liganta.Data;
using Liganta.Data.Demo;
using Microsoft.EntityFrameworkCore;

namespace Liganta.UI.Ekranlar.Giris;

public sealed class OrnekVeriYukleyici : IOrnekVeriYukleyici
{
    private readonly IDbContextFactory<LigantaDbContext> _fabrika;
    private readonly TimeProvider _saat;

    public OrnekVeriYukleyici(IDbContextFactory<LigantaDbContext> fabrika, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(fabrika);
        ArgumentNullException.ThrowIfNull(saat);
        _fabrika = fabrika;
        _saat = saat;
    }

    public Task YukleAsync(CancellationToken iptal, IProgress<string>? ilerleme = null) => Task.Run(async () =>
    {
        await using var baglam = await _fabrika.CreateDbContextAsync(iptal);
        await new DemoVeriYukleyici().OrnekVerilerleBaslatAsync(baglam, TurkiyeSaati.SimdiUtc(_saat), iptal, ilerleme);
    }, iptal);
}
