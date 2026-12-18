using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Core.Metin;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class KullaniciRepository : IKullaniciRepository, IKullaniciYonetimRepository
{
    private readonly LigantaDbContext _baglam;

    public KullaniciRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public Task<Kullanici?> GetirAsync(Guid id, CancellationToken iptal = default) =>
        _baglam.Kullanicilar.FirstOrDefaultAsync(k => k.Id == id, iptal);

    public Task<Kullanici?> KullaniciAdiylaBulAsync(string kullaniciAdi, CancellationToken iptal = default)
    {
        var aranan = Kullanici.KullaniciAdiNormallestir(kullaniciAdi);
        if (aranan.Length == 0)
        {
            return Task.FromResult<Kullanici?>(null);
        }
        return _baglam.Kullanicilar.FirstOrDefaultAsync(k => k.KullaniciAdi == aranan, iptal);
    }

    public async Task<IReadOnlyList<Kullanici>> ListeleAsync(bool sadeceAktifler = false, CancellationToken iptal = default)
    {
        var sorgu = _baglam.Kullanicilar.AsQueryable();
        if (sadeceAktifler)
        {
            sorgu = sorgu.Where(k => k.Aktif);
        }
        var kullanicilar = await sorgu.ToListAsync(iptal);
        return kullanicilar
            .OrderBy(k => k.AdSoyad, TurkceArama.Siralayici)
            .ThenBy(k => k.KullaniciAdi, StringComparer.Ordinal)
            .ToList();
    }

    public async Task EkleAsync(Kullanici kullanici, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(kullanici);
        await _baglam.Kullanicilar.AddAsync(kullanici, iptal);
    }

    public Task GuncelleAsync(Kullanici kullanici, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(kullanici);
        _baglam.IzlenmiyorsaGuncelle(kullanici);
        return Task.CompletedTask;
    }

    public Task<bool> IslemKaydiVarMiAsync(Guid kullaniciId, CancellationToken iptal = default)
    {
        var sayilmayanlar = DenetimKaydi.IslemSayilmayanlar.ToList();
        return _baglam.DenetimKayitlari
            .AnyAsync(d => d.KullaniciId == kullaniciId && !sayilmayanlar.Contains(d.Islem), iptal);
    }

    public Task SilAsync(Kullanici kullanici, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(kullanici);
        _baglam.Kullanicilar.Remove(kullanici);
        return Task.CompletedTask;
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default) => _baglam.SaveChangesAsync(iptal);
}
