using Liganta.Core.Arayuzler;
using Liganta.Core.Cariler;

namespace Liganta.Tests.Sahteler;

public sealed class SahteCariHesapRepository : ICariHesapRepository
{
    public List<CariHesap> Hesaplar { get; } = [];

    public List<CariHareket> Hareketler { get; } = [];

    public int KaydetSayisi { get; private set; }

    public Task<CariHesap?> GetirAsync(Guid cariHesapId, CancellationToken iptal = default)
        => Task.FromResult(Hesaplar.FirstOrDefault(h => h.Id == cariHesapId));

    public Task<CariHesap?> HastaninHesabiniGetirAsync(Guid hastaId, CancellationToken iptal = default)
        => Task.FromResult(Hesaplar.FirstOrDefault(h => h.HastaId == hastaId));

    public Task<IReadOnlyList<CariHesap>> KurumlariGetirAsync(CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<CariHesap>>(Hesaplar.Where(h => h.Tur == CariHesapTuru.Kurum).ToList());

    public Task<IReadOnlyList<CariHesap>> BorcluHesaplariGetirAsync(CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<CariHesap>>(Hesaplar.Where(h => h.BorcluMu).ToList());

    public Task<IReadOnlyList<CariHareket>> HareketleriGetirAsync(Guid cariHesapId, DateOnly? baslangic = null, DateOnly? bitis = null, CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<CariHareket>>(Hareketler.Where(h => h.CariHesapId == cariHesapId).ToList());

    public Task EkleAsync(CariHesap hesap, CancellationToken iptal = default)
    {
        Hesaplar.Add(hesap);
        return Task.CompletedTask;
    }

    public Task GuncelleAsync(CariHesap hesap, CancellationToken iptal = default) => Task.CompletedTask;

    public Task HareketEkleAsync(CariHareket hareket, CancellationToken iptal = default)
    {
        Hareketler.Add(hareket);
        return Task.CompletedTask;
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default)
    {
        KaydetSayisi++;
        return Task.FromResult(0);
    }
}
