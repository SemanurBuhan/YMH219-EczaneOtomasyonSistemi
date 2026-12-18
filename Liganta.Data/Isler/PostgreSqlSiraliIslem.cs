using Liganta.Core.Arayuzler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Isler;

public sealed class PostgreSqlSiraliIslem : ISiraliIslem
{
    private readonly LigantaDbContext _baglam;

    public PostgreSqlSiraliIslem(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task<T> SiraylaAsync<T>(IReadOnlyCollection<string> anahtarlar, Func<CancellationToken, Task<T>> islem, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(anahtarlar);
        ArgumentNullException.ThrowIfNull(islem);

        if (_baglam.Database.CurrentTransaction is not null)
        {
            await KilitleAsync(anahtarlar, iptal);
            return await islem(iptal);
        }

        await using var islemKapsami = await _baglam.Database.BeginTransactionAsync(iptal);
        await KilitleAsync(anahtarlar, iptal);
        _baglam.ChangeTracker.Clear();
        var sonuc = await islem(iptal);
        await islemKapsami.CommitAsync(iptal);
        return sonuc;
    }

    private async Task KilitleAsync(IReadOnlyCollection<string> anahtarlar, CancellationToken iptal)
    {
        foreach (var anahtar in anahtarlar.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            await _baglam.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({anahtar}, 0))", iptal);
        }
    }
}
