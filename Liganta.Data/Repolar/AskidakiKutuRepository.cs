using Liganta.Core.Arayuzler;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class AskidakiKutuRepository : IAskidakiKutuRepository
{
    private readonly LigantaDbContext _baglam;

    public AskidakiKutuRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task<int> SahipsizAyrilmisKutulariBirakAsync(DateTime sinir, DateTime zaman, CancellationToken iptal = default)
    {
        var etkilenen = await _baglam.KarekodKutulari
            .Where(k => k.Durum == KarekodKutuDurumu.Ayrildi
                && (k.SonDurumTarihi == null || k.SonDurumTarihi < sinir)
                && !_baglam.SatisKalemleri.Any(kalem => kalem.KarekodKutuId == k.Id
                    && kalem.KutuAyrildi
                    && _baglam.Satislar.Any(s => s.Id == kalem.SatisId && s.Durum == SatisDurumu.Acik)))
            .ExecuteUpdateAsync(k => k
                .SetProperty(x => x.Durum, KarekodKutuDurumu.Stokta)
                .SetProperty(x => x.SonDurumTarihi, zaman), iptal);

        if (etkilenen > 0)
        {
            foreach (var izlenen in _baglam.KarekodKutulari.Local.Where(k => k.Durum == KarekodKutuDurumu.Ayrildi).ToList())
            {
                await _baglam.Entry(izlenen).ReloadAsync(iptal);
            }
        }
        return etkilenen;
    }
}
