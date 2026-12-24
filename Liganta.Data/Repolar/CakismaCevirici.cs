using Liganta.Core.Hastalar;
using Liganta.Core.Kalicilik;
using Liganta.Core.Kasalar;
using Liganta.Core.Receteler;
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
            ReceteEklemesiniBirak(baglam, hata.Entries);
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

    private static void ReceteEklemesiniBirak(LigantaDbContext baglam, IReadOnlyList<EntityEntry> hataliKayitlar)
    {
        if (!hataliKayitlar.Any(k => ReceteKaydiMi(k.Entity)))
        {
            return;
        }
        foreach (var kayit in baglam.ChangeTracker.Entries().Where(k => k.State == EntityState.Added && ReceteKaydiMi(k.Entity)).ToList())
        {
            kayit.State = EntityState.Detached;
        }
    }

    private static bool ReceteKaydiMi(object varlik) => varlik is Recete or ReceteKalemi or EslenenKutu or Rapor or Hasta;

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
        if (ButunAnahtari(kayit.Entity) is not { } anahtar)
        {
            yield return kayit;
            yield break;
        }
        foreach (var izlenen in baglam.ChangeTracker.Entries().ToList())
        {
            if (ButunAnahtari(izlenen.Entity) == anahtar)
            {
                yield return izlenen;
            }
        }
        yield return kayit;
    }

    private static (Type Tur, Guid Id)? ButunAnahtari(object varlik) => varlik switch
    {
        Satis s => (typeof(Satis), s.Id),
        SatisKalemi k => (typeof(Satis), k.SatisId),
        Odeme o => (typeof(Satis), o.SatisId),
        KasaOturumu ko => (typeof(KasaOturumu), ko.Id),
        KasaHareketi kh => (typeof(KasaOturumu), kh.KasaOturumuId),
        _ => null
    };
}
