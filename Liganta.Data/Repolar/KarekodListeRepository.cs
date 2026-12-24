using Liganta.Core.Arayuzler;
using Liganta.Core.Its;
using Liganta.Core.Stok;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class KarekodListeRepository : IKarekodListeRepository
{
    private readonly LigantaDbContext _baglam;

    public KarekodListeRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task<IReadOnlyList<KarekodKutu>> SeriNoIleBulAsync(string seriNo, CancellationToken iptal = default) =>
        await _baglam.KarekodKutulari.AsNoTracking().Where(k => k.SeriNo == seriNo).Take(2).ToListAsync(iptal);

    public Task DeaktivasyonEkleAsync(Deaktivasyon kayit, CancellationToken iptal = default)
    {
        _baglam.Deaktivasyonlar.Add(kayit);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<DeaktivasyonSatiri>> DeaktivasyonlariGetirAsync(CancellationToken iptal = default) =>
        await (from d in _baglam.Deaktivasyonlar.AsNoTracking()
               join k in _baglam.KarekodKutulari.AsNoTracking() on d.KarekodKutuId equals k.Id
               join p in _baglam.StokPartileri.AsNoTracking() on k.StokPartisiId equals p.Id
               join u in _baglam.Urunler.AsNoTracking() on p.UrunId equals u.Id
               join s in _baglam.Kullanicilar.AsNoTracking() on d.KullaniciId equals s.Id
               orderby d.Zaman descending
               select new DeaktivasyonSatiri(d.Id, u.Ad, k.SeriNo, k.PartiNo, k.SonKullanmaTarihi, d.Neden, d.Aciklama, d.Zaman, s.AdSoyad,
                   _baglam.ItsBildirimleri
                       .Where(b => b.KarekodKutuId == k.Id && b.Tur == ItsBildirimTuru.Deaktivasyon)
                       .OrderByDescending(b => b.OlusturmaZamani)
                       .Select(b => (ItsBildirimDurumu?)b.Durum)
                       .FirstOrDefault()))
            .ToListAsync(iptal);

    public Task BozukEkleAsync(BozukKarekod kayit, CancellationToken iptal = default)
    {
        _baglam.BozukKarekodlar.Add(kayit);
        return Task.CompletedTask;
    }

    public async Task<BozukKarekod?> BozukGetirAsync(Guid id, CancellationToken iptal = default)
    {
        var kayit = await _baglam.BozukKarekodlar.FirstOrDefaultAsync(b => b.Id == id, iptal);
        if (kayit is not null)
        {
            await _baglam.Entry(kayit).ReloadAsync(iptal);
        }
        return kayit;
    }

    public async Task<IReadOnlyList<BozukKarekodSatiri>> BozuklariGetirAsync(CancellationToken iptal = default) =>
        await (from b in _baglam.BozukKarekodlar.AsNoTracking()
               join u in _baglam.Urunler.AsNoTracking() on b.UrunId equals u.Id
               join s in _baglam.Kullanicilar.AsNoTracking() on b.KullaniciId equals s.Id
               orderby b.Durum == BozukKarekodDurumu.Cozuldu, b.KayitZamani descending
               select new BozukKarekodSatiri(b.Id, u.Ad, b.Sorun, b.DepoAdi, b.Not, b.Durum, b.KayitZamani, b.SonDurumZamani, s.AdSoyad))
            .ToListAsync(iptal);

    public Task KaydetAsync(CancellationToken iptal = default) => _baglam.CakismayiCevirerekKaydetAsync(iptal);
}
