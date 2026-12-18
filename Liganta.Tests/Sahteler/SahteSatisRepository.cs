using Liganta.Core.Arayuzler;
using Liganta.Core.Satislar;

namespace Liganta.Tests.Sahteler;

public sealed class SahteSatisRepository : ISatisRepository
{
    public List<Satis> Satislar { get; } = [];

    public int KaydetSayisi { get; private set; }

    public Task<Satis?> GetirAsync(Guid satisId, CancellationToken iptal = default)
        => Task.FromResult(Satislar.FirstOrDefault(s => s.Id == satisId));

    public Task<IReadOnlyList<Satis>> AcikSatislariGetirAsync(Guid? kullaniciId = null, CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<Satis>>(Satislar.Where(s => s.AcikMi && (kullaniciId is null || s.KullaniciId == kullaniciId)).ToList());

    public Task<int> GunlukSatisSayisiAsync(DateOnly gun, CancellationToken iptal = default)
        => Task.FromResult(Satislar.Count(s => DateOnly.FromDateTime(s.Tarih) == gun));

    public Task EkleAsync(Satis satis, CancellationToken iptal = default)
    {
        Satislar.Add(satis);
        return Task.CompletedTask;
    }

    public Task GuncelleAsync(Satis satis, CancellationToken iptal = default) => Task.CompletedTask;

    public Task<int> KaydetAsync(CancellationToken iptal = default)
    {
        KaydetSayisi++;
        return Task.FromResult(0);
    }
}
