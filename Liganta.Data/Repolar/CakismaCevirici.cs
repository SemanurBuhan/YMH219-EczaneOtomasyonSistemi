using Liganta.Core.Kalicilik;
using Liganta.Core.Satislar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Npgsql;

namespace Liganta.Data.Repolar;

internal static class CakismaCevirici
{
    public static async Task<int> CakismayiCevirerekKaydetAsync(this LigantaDbContext baglam, CancellationToken iptal = default)
    {
        try
        {
            return await baglam.SaveChangesAsync(iptal);
        }
        catch (DbUpdateConcurrencyException hata)
        {
            KayitlariBirak(baglam, hata.Entries);
            throw new EszamanlilikHatasi(hata);
        }
        catch (DbUpdateException hata) when (BenzersizlikIhlali(hata) is { } pg)
        {
            KayitlariBirak(baglam, hata.Entries);
            throw new BenzersizlikHatasi(pg.ConstraintName, hata);
        }
    }

    private static PostgresException? BenzersizlikIhlali(DbUpdateException hata)
    {
        for (Exception? ic = hata.InnerException; ic is not null; ic = ic.InnerException)
        {
            if (ic is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
            {
                return pg;
            }
        }
        return null;
    }

    private static void KayitlariBirak(LigantaDbContext baglam, IReadOnlyList<EntityEntry> hataliKayitlar)
    {
        var birakilacaklar = new HashSet<EntityEntry>();
        foreach (var kayit in hataliKayitlar)
        {
            foreach (var ilgili in SatisButunuyleBirlikte(baglam, kayit))
            {
                birakilacaklar.Add(ilgili);
            }
        }
        foreach (var kayit in birakilacaklar)
        {
            if (kayit.State != EntityState.Detached)
            {
                kayit.State = EntityState.Detached;
            }
        }
    }

    private static IEnumerable<EntityEntry> SatisButunuyleBirlikte(LigantaDbContext baglam, EntityEntry kayit)
    {
        Guid? satisId = kayit.Entity switch
        {
            Satis s => s.Id,
            SatisKalemi k => k.SatisId,
            Odeme o => o.SatisId,
            _ => null
        };
        if (satisId is not { } id)
        {
            yield return kayit;
            yield break;
        }
        foreach (var izlenen in baglam.ChangeTracker.Entries().ToList())
        {
            var ait = izlenen.Entity switch
            {
                Satis s => s.Id == id,
                SatisKalemi k => k.SatisId == id,
                Odeme o => o.SatisId == id,
                _ => false
            };
            if (ait)
            {
                yield return izlenen;
            }
        }
        yield return kayit;
    }
}
