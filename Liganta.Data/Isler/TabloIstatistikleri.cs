using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Isler;

internal static class TabloIstatistikleri
{
    public static async Task YenileAsync(LigantaDbContext baglam, CancellationToken iptal)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        if (!baglam.Database.IsNpgsql())
        {
            return;
        }
        var tablolar = baglam.Model.GetEntityTypes()
            .Where(t => t.GetTableName() is not null && t.GetSchema() is not null)
            .Select(t => $"\"{t.GetSchema()}\".\"{t.GetTableName()}\"")
            .Distinct();
#pragma warning disable EF1002
        await baglam.Database.ExecuteSqlRawAsync($"ANALYZE {string.Join(", ", tablolar)}", iptal);
#pragma warning restore EF1002
    }
}
