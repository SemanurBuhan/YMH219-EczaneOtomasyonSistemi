using Liganta.Core.Arayuzler;
using Liganta.Core.Stok;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class KarekodKutuRepository : IKarekodKutuRepository
{
    private readonly LigantaDbContext _baglam;

    public KarekodKutuRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public Task<KarekodKutu?> KutuGetirAsync(Guid kutuId, CancellationToken iptal = default) =>
        _baglam.KarekodKutulari.FirstOrDefaultAsync(k => k.Id == kutuId, iptal);

    public Task<bool> AyirAsync(Guid kutuId, DateTime zaman, CancellationToken iptal = default) =>
        DurumDegistirAsync(kutuId, KarekodKutuDurumu.Stokta, KarekodKutuDurumu.Ayrildi, zaman, iptal);

    public Task<bool> AyirmayiBirakAsync(Guid kutuId, DateTime zaman, CancellationToken iptal = default) =>
        DurumDegistirAsync(kutuId, KarekodKutuDurumu.Ayrildi, KarekodKutuDurumu.Stokta, zaman, iptal);

    private async Task<bool> DurumDegistirAsync(Guid kutuId, KarekodKutuDurumu beklenen, KarekodKutuDurumu yeni, DateTime zaman, CancellationToken iptal)
    {
        var etkilenen = await _baglam.KarekodKutulari
            .Where(k => k.Id == kutuId && k.Durum == beklenen)
            .ExecuteUpdateAsync(k => k
                .SetProperty(x => x.Durum, yeni)
                .SetProperty(x => x.SonDurumTarihi, zaman), iptal);

        var izlenen = _baglam.KarekodKutulari.Local.FirstOrDefault(k => k.Id == kutuId);
        if (izlenen is not null)
        {
            await _baglam.Entry(izlenen).ReloadAsync(iptal);
        }
        return etkilenen == 1;
    }
}
