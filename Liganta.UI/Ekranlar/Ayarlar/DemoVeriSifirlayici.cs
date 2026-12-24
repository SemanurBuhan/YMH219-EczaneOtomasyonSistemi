using Liganta.Core.DisSistemler;
using Liganta.Core.Zaman;
using Liganta.Data;
using Liganta.Data.Demo;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Ekranlar.Ayarlar;

public sealed class DemoVeriSifirlayici : IDemoVeriSifirlayici
{
    private readonly IServiceProvider _hizmetler;

    public DemoVeriSifirlayici(IServiceProvider hizmetler)
    {
        _hizmetler = hizmetler ?? throw new ArgumentNullException(nameof(hizmetler));
    }

    public async Task SifirlaAsync(string? sifirlayanKullaniciAdi, CancellationToken iptal, IProgress<string>? ilerleme = null)
    {
        await using var baglam = await _hizmetler.GetRequiredService<IDbContextFactory<LigantaDbContext>>().CreateDbContextAsync(iptal);
        var saat = _hizmetler.GetRequiredService<TimeProvider>();
        await new DemoVeriYukleyici().SifirlaAsync(baglam, TurkiyeSaati.SimdiUtc(saat), sifirlayanKullaniciAdi, iptal, ilerleme);
        _hizmetler.GetRequiredService<MedulaSimulatoru>().BellegiSifirla();
    }
}
