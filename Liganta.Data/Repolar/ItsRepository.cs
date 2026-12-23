using Liganta.Core.Arayuzler;
using Liganta.Core.Its;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class ItsRepository : IItsRepository
{
    private readonly LigantaDbContext _baglam;

    public ItsRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task<IReadOnlyList<YerelKutu>> YerelKutulariGetirAsync(CancellationToken iptal = default)
    {
        var satirlar = await (from k in _baglam.KarekodKutulari.AsNoTracking()
                              join p in _baglam.StokPartileri.AsNoTracking() on k.StokPartisiId equals p.Id
                              join u in _baglam.Urunler.AsNoTracking() on p.UrunId equals u.Id
                              select new { k.Id, p.UrunId, u.Ad, k.Gtin, k.SeriNo, k.PartiNo, k.SonKullanmaTarihi, k.Durum })
            .ToListAsync(iptal);
        return satirlar.Select(s => new YerelKutu(s.Id, s.UrunId, s.Ad, s.Gtin.Gtin14, s.SeriNo, s.PartiNo, s.SonKullanmaTarihi, s.Durum)).ToList();
    }

    public async Task<IReadOnlyDictionary<string, (Guid Id, string Ad)>> GtinUrunleriniGetirAsync(CancellationToken iptal = default)
    {
        var urunler = await _baglam.Urunler.AsNoTracking().Select(u => new { u.Id, u.Ad, u.Barkod }).ToListAsync(iptal);
        var sozluk = new Dictionary<string, (Guid Id, string Ad)>();
        foreach (var urun in urunler)
        {
            sozluk.TryAdd(urun.Barkod.Gtin14, (urun.Id, urun.Ad));
        }
        return sozluk;
    }

    public async Task<IReadOnlySet<Guid>> SiradakiKutulariGetirAsync(CancellationToken iptal = default) =>
        (await _baglam.ItsBildirimleri.AsNoTracking()
            .Where(b => b.Durum == ItsBildirimDurumu.Bekliyor)
            .Select(b => b.KarekodKutuId)
            .ToListAsync(iptal)).ToHashSet();

    public Task BildirimEkleAsync(ItsBildirimi bildirim, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(bildirim);
        _baglam.ItsBildirimleri.Add(bildirim);
        return Task.CompletedTask;
    }

    public Task<ItsBildirimi?> KutununBekleyenBildiriminiGetirAsync(Guid kutuId, ItsBildirimTuru tur, CancellationToken iptal = default) =>
        _baglam.ItsBildirimleri
            .Where(b => b.KarekodKutuId == kutuId && b.Tur == tur && b.Durum != ItsBildirimDurumu.Gonderildi)
            .OrderByDescending(b => b.OlusturmaZamani)
            .FirstOrDefaultAsync(iptal);

    public async Task<IReadOnlyList<ItsBildirimi>> BekleyenBildirimleriGetirAsync(int enFazla, CancellationToken iptal = default) =>
        await _baglam.ItsBildirimleri
            .Where(b => b.Durum == ItsBildirimDurumu.Bekliyor)
            .OrderBy(b => b.OlusturmaZamani)
            .Take(enFazla)
            .ToListAsync(iptal);

    public Task KarsilastirmaEkleAsync(ItsKarsilastirmaKaydi kayit, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(kayit);
        _baglam.ItsKarsilastirmalari.Add(kayit);
        return Task.CompletedTask;
    }

    public Task<ItsKarsilastirmaKaydi?> SonKarsilastirmaAsync(CancellationToken iptal = default) =>
        _baglam.ItsKarsilastirmalari.OrderByDescending(k => k.Zaman).FirstOrDefaultAsync(iptal);

    public Task KaydetAsync(CancellationToken iptal = default) => _baglam.CakismayiCevirerekKaydetAsync(iptal);
}
