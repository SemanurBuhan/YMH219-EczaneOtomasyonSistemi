using Liganta.Core.Arayuzler;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;

namespace Liganta.Tests.Sahteler;

public sealed class SahteKesintiRepository : IKesintiRepository
{
    public Dictionary<string, Guid> Receteler { get; } = [];

    public List<SutKurali> Kurallar { get; } = [];

    public List<KesintiKaydi> Kayitlar { get; } = [];

    public int KaydetmeSayisi { get; private set; }

    public Task<Guid?> ReceteIdBulAsync(string eReceteNo, CancellationToken iptal = default) =>
        Task.FromResult(Receteler.TryGetValue(eReceteNo, out var id) ? id : (Guid?)null);

    public Task<bool> KuralVarMiAsync(Guid kuralId, CancellationToken iptal = default) =>
        Task.FromResult(Kurallar.Any(k => k.Id == kuralId));

    public Task EkleAsync(KesintiKaydi kayit, CancellationToken iptal = default)
    {
        Kayitlar.Add(kayit);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<KesintiSatiri>> TarihtenSonrakileriGetirAsync(DateOnly baslangic, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<KesintiSatiri>>(Kayitlar
            .Where(k => k.Tarih >= baslangic)
            .Select(k =>
            {
                var kural = Kurallar.FirstOrDefault(x => x.Id == k.IlgiliSutKuraliId);
                var no = Receteler.FirstOrDefault(r => r.Value == k.ReceteId).Key;
                return new KesintiSatiri(k.Id, k.Tarih, k.Tutar, k.SgkGerekcesi, no, k.IlgiliSutKuraliId, kural?.Kod, kural?.Tip, k.ItirazDurumu);
            })
            .ToList());

    public Task KaydetAsync(CancellationToken iptal = default)
    {
        KaydetmeSayisi++;
        return Task.CompletedTask;
    }
}
