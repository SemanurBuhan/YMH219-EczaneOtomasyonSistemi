using Liganta.Core.Arayuzler;
using Liganta.Core.Hastalar;

namespace Liganta.Tests.Sahteler;

public sealed class SahteHastaRepository : IHastaRepository
{
    public List<Hasta> Hastalar { get; } = [];

    public int KaydetSayisi { get; private set; }

    public Task<Hasta?> GetirAsync(Guid hastaId, CancellationToken iptal = default)
        => Task.FromResult(Hastalar.FirstOrDefault(h => h.Id == hastaId));

    public Task<Hasta?> TcIleBulAsync(TcKimlikNo tcKimlikNo, CancellationToken iptal = default)
        => Task.FromResult(Hastalar.FirstOrDefault(h => h.TcKimlikNo?.Deger == tcKimlikNo.Deger));

    public Task<IReadOnlyList<Hasta>> TumunuGetirAsync(int enFazla = 500, CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<Hasta>>(Hastalar.OrderBy(h => h.AdSoyad).Take(enFazla).ToList());

    public Task<int> SayAsync(CancellationToken iptal = default) => Task.FromResult(Hastalar.Count);

    public Task<IReadOnlyList<Hasta>> AraAsync(string metin, int enFazla = 50, CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<Hasta>>(Hastalar
            .Where(h => h.AdSoyad.Contains(metin, StringComparison.CurrentCultureIgnoreCase) || (h.Telefon is not null && h.Telefon.Deger == metin))
            .Take(enFazla)
            .ToList());

    public Task EkleAsync(Hasta hasta, CancellationToken iptal = default)
    {
        Hastalar.Add(hasta);
        return Task.CompletedTask;
    }

    public Task GuncelleAsync(Hasta hasta, CancellationToken iptal = default) => Task.CompletedTask;

    public Task<int> KaydetAsync(CancellationToken iptal = default)
    {
        KaydetSayisi++;
        return Task.FromResult(0);
    }
}
