using Liganta.Core.Arayuzler;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class SutTakipRepository : ISutTakipRepository
{
    private readonly LigantaDbContext _baglam;

    public SutTakipRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public Task<bool> KaynakNoVarMiAsync(string kaynakNo, CancellationToken iptal = default) =>
        _baglam.SutDuyurulari.AnyAsync(d => d.KaynakNo == kaynakNo, iptal);

    public Task<SutKurali?> SonKuraliGetirAsync(string kod, CancellationToken iptal = default) =>
        _baglam.SutKurallari
            .Where(k => k.Kod == kod && k.OnayZamani != null)
            .OrderByDescending(k => k.GecerlilikBaslangic)
            .FirstOrDefaultAsync(iptal);

    public Task EkleAsync(SutDuyurusu duyuru, SutKurali taslak, CancellationToken iptal = default)
    {
        _baglam.SutKurallari.Add(taslak);
        _baglam.SutDuyurulari.Add(duyuru);
        return Task.CompletedTask;
    }

    public Task<SutDuyurusu?> DuyuruGetirAsync(Guid id, CancellationToken iptal = default) =>
        _baglam.SutDuyurulari.FirstOrDefaultAsync(d => d.Id == id, iptal);

    public Task<SutKurali?> KuralGetirAsync(Guid id, CancellationToken iptal = default) =>
        _baglam.SutKurallari.FirstOrDefaultAsync(k => k.Id == id, iptal);

    public async Task<IReadOnlyList<BekleyenSutDegisikligi>> BekleyenleriGetirAsync(CancellationToken iptal = default) =>
        (await (from d in _baglam.SutDuyurulari.AsNoTracking()
                join k in _baglam.SutKurallari.AsNoTracking() on d.KuralId equals k.Id
                where d.Durum == SutDuyuruDurumu.Bekliyor
                orderby d.YayinTarihi descending, d.KaynakNo
                select new { d, k }).ToListAsync(iptal))
        .Select(x => new BekleyenSutDegisikligi(x.d, x.k))
        .ToList();

    public async Task<IReadOnlyList<SutKarari>> SonKararlariGetirAsync(int adet, CancellationToken iptal = default) =>
        await (from d in _baglam.SutDuyurulari.AsNoTracking()
               where d.KararZamani != null
               join u in _baglam.Kullanicilar.AsNoTracking() on d.KararVerenKullaniciId equals u.Id into kullanicilar
               from u in kullanicilar.DefaultIfEmpty()
               orderby d.KararZamani descending
               select new SutKarari(d.Id, d.KararZamani!.Value, d.Baslik, d.Tur == SutDuyuruTuru.ResmiGazete ? "Resmî Gazete" : "SGK duyurusu",
                   d.YururlukTarihi, d.Durum, u != null ? u.AdSoyad : null, d.RetNedeni))
            .Take(adet)
            .ToListAsync(iptal);

    public async Task<IReadOnlyList<SutKurali>> KurallariGetirAsync(CancellationToken iptal = default) =>
        await _baglam.SutKurallari.AsNoTracking().ToListAsync(iptal);

    public Task KaydetAsync(CancellationToken iptal = default) => _baglam.CakismayiCevirerekKaydetAsync(iptal);
}
