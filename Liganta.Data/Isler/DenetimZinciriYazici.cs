using System.Data.Common;
using Liganta.Core.Denetim;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Liganta.Data.Isler;

internal sealed class DenetimZinciriYazici : DbTransactionInterceptor
{
    private const string ZincirKilidiAnahtari = "liganta:denetim-zinciri";

    public static DenetimZinciriYazici Ornek { get; } = new();

    private DenetimZinciriYazici()
    {
    }

    public override async ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction, TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is LigantaDbContext baglam)
        {
            await YazAsync(baglam, baglam.BekleyenDenetimleriAl(eventData.TransactionId), cancellationToken);
        }
        return result;
    }

    public override InterceptionResult TransactionCommitting(DbTransaction transaction, TransactionEventData eventData, InterceptionResult result)
    {
        if (eventData.Context is LigantaDbContext baglam && baglam.BekleyenDenetimleriAl(eventData.TransactionId).Count > 0)
        {
            throw new InvalidOperationException("Denetim kaydı içeren işlem CommitAsync ile tamamlanmalıdır.");
        }
        return result;
    }

    private static async Task YazAsync(LigantaDbContext baglam, IReadOnlyList<DenetimKaydi> kayitlar, CancellationToken iptal)
    {
        if (kayitlar.Count == 0)
        {
            return;
        }
        if (baglam.Database.IsNpgsql())
        {
            await baglam.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({ZincirKilidiAnahtari}, 0))", iptal);
        }
        var son = await baglam.DenetimKayitlari.AsNoTracking()
            .OrderByDescending(d => d.Sira)
            .Select(d => new { d.Sira, d.Ozet })
            .FirstOrDefaultAsync(iptal);
        var sira = son?.Sira ?? 0;
        var onceki = son?.Ozet ?? DenetimZinciri.BaslangicOzeti;
        var tablo = baglam.Database.IsNpgsql() ? "kimlik.denetim_kayitlari" : "denetim_kayitlari";
        var komut = $"INSERT INTO {tablo} (id, tarih, kullanici_id, kullanici_adi, islem, aciklama, sira, onceki_ozet, ozet, ozet_surumu) VALUES ({{0}}, {{1}}, {{2}}, {{3}}, {{4}}, {{5}}, {{6}}, {{7}}, {{8}}, {{9}})";
        foreach (var kayit in kayitlar)
        {
            kayit.ZincireEkle(++sira, onceki, Sha256OzetHesaplayici.Ornek);
            object?[] degerler = [kayit.Id, kayit.Tarih, kayit.KullaniciId, kayit.KullaniciAdi, (int)kayit.Islem, kayit.Aciklama, kayit.Sira, kayit.OncekiOzet, kayit.Ozet, kayit.OzetSurumu];
            await baglam.Database.ExecuteSqlRawAsync(komut, degerler!, iptal);
            onceki = kayit.Ozet;
        }
    }
}
