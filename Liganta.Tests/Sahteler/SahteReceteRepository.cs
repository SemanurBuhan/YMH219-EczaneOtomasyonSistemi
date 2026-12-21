using Liganta.Core.Arayuzler;
using Liganta.Core.Receteler;

namespace Liganta.Tests.Sahteler;

public sealed class SahteReceteRepository : IReceteRepository
{
    public List<Recete> Receteler { get; } = [];

    public List<Rapor> Raporlar { get; } = [];

    public int KaydetSayisi { get; private set; }

    public Task<Recete?> GetirAsync(Guid receteId, CancellationToken iptal = default) =>
        Task.FromResult(Receteler.FirstOrDefault(r => r.Id == receteId));

    public Task<Recete?> EReceteNoIleBulAsync(string eReceteNo, CancellationToken iptal = default)
    {
        var no = Recete.EReceteNoDogrula(eReceteNo);
        return Task.FromResult(Receteler.FirstOrDefault(r => r.EReceteNo == no));
    }

    public Task<IReadOnlyList<Recete>> HastaninReceteleriAsync(Guid hastaId, DateTime kayitBaslangiciUtc, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<Recete>>(Receteler.Where(r => r.HastaId == hastaId && r.KayitZamani >= kayitBaslangiciUtc).ToList());

    public Task<IReadOnlyList<Recete>> DurumaGoreGetirAsync(ReceteDurumu durum, int enFazla = 200, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<Recete>>(Receteler.Where(r => r.Durum == durum).Take(enFazla).ToList());

    public Task<Rapor?> RaporBulAsync(Guid hastaId, string raporNo, CancellationToken iptal = default) =>
        Task.FromResult(Raporlar.FirstOrDefault(r => r.HastaId == hastaId && r.RaporNo == raporNo.Trim()));

    public Task<IReadOnlyList<Rapor>> RaporlariGetirAsync(IReadOnlyCollection<Guid> raporIdleri, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<Rapor>>(Raporlar.Where(r => raporIdleri.Contains(r.Id)).ToList());

    public Task EkleAsync(Recete recete, CancellationToken iptal = default)
    {
        if (Receteler.Any(r => r.EReceteNo == recete.EReceteNo))
        {
            throw new InvalidOperationException("Aynı e-reçete numarası iki kez eklendi.");
        }
        Receteler.Add(recete);
        return Task.CompletedTask;
    }

    public Task RaporEkleAsync(Rapor rapor, CancellationToken iptal = default)
    {
        Raporlar.Add(rapor);
        return Task.CompletedTask;
    }

    public Task GuncelleAsync(Recete recete, CancellationToken iptal = default) => Task.CompletedTask;

    public Task<int> KaydetAsync(CancellationToken iptal = default)
    {
        KaydetSayisi++;
        return Task.FromResult(1);
    }
}
