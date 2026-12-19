using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Isler;

public sealed class PostgreSqlSiraliIslem : ISiraliIslem
{
    public const string VeriKilidiAnahtari = "liganta:veri";

    private readonly LigantaDbContext _baglam;
    private readonly IOturum _oturum;

    public PostgreSqlSiraliIslem(LigantaDbContext baglam, IOturum oturum)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        ArgumentNullException.ThrowIfNull(oturum);
        _baglam = baglam;
        _oturum = oturum;
    }

    public Task<T> SiraylaAsync<T>(IReadOnlyCollection<string> anahtarlar, Func<CancellationToken, Task<T>> islem, CancellationToken iptal = default) =>
        CalistirAsync(anahtarlar, islem, oturumDenetlensin: true, iptal);

    public Task<T> OturumsuzSiraylaAsync<T>(IReadOnlyCollection<string> anahtarlar, Func<CancellationToken, Task<T>> islem, CancellationToken iptal = default) =>
        CalistirAsync(anahtarlar, islem, oturumDenetlensin: false, iptal);

    public static Task VeriKilidiniTekBasinaAlAsync(LigantaDbContext baglam, CancellationToken iptal)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        return baglam.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({VeriKilidiAnahtari}, 0))", iptal);
    }

    private async Task<T> CalistirAsync<T>(IReadOnlyCollection<string> anahtarlar, Func<CancellationToken, Task<T>> islem, bool oturumDenetlensin, CancellationToken iptal)
    {
        ArgumentNullException.ThrowIfNull(anahtarlar);
        ArgumentNullException.ThrowIfNull(islem);

        if (_baglam.Database.CurrentTransaction is not null)
        {
            await KilitleAsync(anahtarlar, iptal);
            return await islem(iptal);
        }

        await using var islemKapsami = await _baglam.Database.BeginTransactionAsync(iptal);
        await _baglam.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock_shared(hashtextextended({VeriKilidiAnahtari}, 0))", iptal);
        if (oturumDenetlensin)
        {
            await OturumuDenetleAsync(iptal);
        }
        await KilitleAsync(anahtarlar, iptal);
        _baglam.ChangeTracker.Clear();
        var sonuc = await islem(iptal);
        await islemKapsami.CommitAsync(iptal);
        return sonuc;
    }

    private async Task OturumuDenetleAsync(CancellationToken iptal)
    {
        if (_oturum.KullaniciId is not { } kullaniciId)
        {
            return;
        }
        var aktif = await _baglam.Kullanicilar
            .AsNoTracking()
            .Where(k => k.Id == kullaniciId)
            .Select(k => (bool?)k.Aktif)
            .FirstOrDefaultAsync(iptal);
        if (aktif != true)
        {
            _oturum.GecersizBildir();
            throw new OturumGecersizHatasi();
        }
    }

    private async Task KilitleAsync(IReadOnlyCollection<string> anahtarlar, CancellationToken iptal)
    {
        foreach (var anahtar in anahtarlar.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            await _baglam.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({anahtar}, 0))", iptal);
        }
    }
}
