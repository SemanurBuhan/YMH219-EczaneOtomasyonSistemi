using Liganta.Core.Arayuzler;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;

namespace Liganta.Tests.Sahteler;

public sealed class SahteSutTakipRepository : ISutTakipRepository
{
    public List<SutDuyurusu> Duyurular { get; } = [];

    public List<SutKurali> Kurallar { get; } = [];

    public Dictionary<Guid, string> KullaniciAdlari { get; } = [];

    public int KaydetmeSayisi { get; private set; }

    public Task<bool> KaynakNoVarMiAsync(string kaynakNo, CancellationToken iptal = default) =>
        Task.FromResult(Duyurular.Any(d => d.KaynakNo == kaynakNo));

    public Task<SutKurali?> SonKuraliGetirAsync(string kod, CancellationToken iptal = default) =>
        Task.FromResult(Kurallar.Where(k => k.Kod == kod && k.OnayliMi).MaxBy(k => k.GecerlilikBaslangic));

    public Task EkleAsync(SutDuyurusu duyuru, SutKurali taslak, CancellationToken iptal = default)
    {
        Duyurular.Add(duyuru);
        Kurallar.Add(taslak);
        return Task.CompletedTask;
    }

    public Task<SutDuyurusu?> DuyuruGetirAsync(Guid id, CancellationToken iptal = default) =>
        Task.FromResult(Duyurular.FirstOrDefault(d => d.Id == id));

    public Task<SutKurali?> KuralGetirAsync(Guid id, CancellationToken iptal = default) =>
        Task.FromResult(Kurallar.FirstOrDefault(k => k.Id == id));

    public Task<IReadOnlyList<BekleyenSutDegisikligi>> BekleyenleriGetirAsync(CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<BekleyenSutDegisikligi>>(Duyurular
            .Where(d => d.Durum == SutDuyuruDurumu.Bekliyor)
            .OrderByDescending(d => d.YayinTarihi)
            .Select(d => new BekleyenSutDegisikligi(d, Kurallar.Single(k => k.Id == d.KuralId)))
            .ToList());

    public Task<IReadOnlyList<SutKarari>> SonKararlariGetirAsync(int adet, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<SutKarari>>(Duyurular
            .Where(d => d.KararZamani is not null)
            .OrderByDescending(d => d.KararZamani)
            .Take(adet)
            .Select(d => new SutKarari(d.Id, d.KararZamani!.Value, d.Baslik, d.KaynakAdi, d.YururlukTarihi, d.Durum,
                d.KararVerenKullaniciId is { } id ? KullaniciAdlari.GetValueOrDefault(id) : null, d.RetNedeni))
            .ToList());

    public Task<IReadOnlyList<SutKurali>> KurallariGetirAsync(CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<SutKurali>>(Kurallar.ToList());

    public Task KaydetAsync(CancellationToken iptal = default)
    {
        KaydetmeSayisi++;
        return Task.CompletedTask;
    }
}
