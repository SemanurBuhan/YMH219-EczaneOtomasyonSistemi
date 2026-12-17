using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class DenetimKaydiRepository : IDenetimKaydiRepository
{
    private readonly LigantaDbContext _baglam;

    public DenetimKaydiRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task EkleAsync(DenetimKaydi kayit, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(kayit);
        await _baglam.DenetimKayitlari.AddAsync(kayit, iptal);
    }

    public async Task<IReadOnlyList<DenetimKaydi>> ListeleAsync(DenetimFiltresi filtre, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(filtre);
        var sorgu = _baglam.DenetimKayitlari.AsNoTracking();
        if (filtre.Baslangic is { } baslangic)
        {
            sorgu = sorgu.Where(d => d.Tarih >= baslangic);
        }
        if (filtre.Bitis is { } bitis)
        {
            sorgu = sorgu.Where(d => d.Tarih < bitis);
        }
        if (filtre.KullaniciAdi is { } kullaniciAdi)
        {
            sorgu = sorgu.Where(d => d.KullaniciAdi == kullaniciAdi);
        }
        if (filtre.Islem is { } islem)
        {
            sorgu = sorgu.Where(d => d.Islem == islem);
        }
        return await sorgu
            .OrderByDescending(d => d.Tarih)
            .Take(filtre.EnFazla)
            .ToListAsync(iptal);
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default) => _baglam.SaveChangesAsync(iptal);
}
