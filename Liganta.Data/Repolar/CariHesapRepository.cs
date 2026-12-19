using Liganta.Core.Arayuzler;
using Liganta.Core.Cariler;
using Liganta.Core.Metin;
using Liganta.Core.Zaman;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class CariHesapRepository : ICariHesapRepository
{
    private readonly LigantaDbContext _baglam;

    public CariHesapRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public Task<CariHesap?> GetirAsync(Guid cariHesapId, CancellationToken iptal = default) =>
        _baglam.CariHesaplar.FirstOrDefaultAsync(h => h.Id == cariHesapId, iptal);

    public Task<CariHesap?> HastaninHesabiniGetirAsync(Guid hastaId, CancellationToken iptal = default) =>
        _baglam.CariHesaplar.FirstOrDefaultAsync(h => h.HastaId == hastaId, iptal);

    public async Task<IReadOnlyList<CariHesap>> KurumlariGetirAsync(CancellationToken iptal = default)
    {
        var kurumlar = await _baglam.CariHesaplar
            .AsNoTracking()
            .Where(h => h.Tur == CariHesapTuru.Kurum)
            .ToListAsync(iptal);
        return kurumlar.OrderBy(h => h.KurumAdi, TurkceArama.Siralayici).ToList();
    }

    public async Task<IReadOnlyList<CariHesap>> BorcluHesaplariGetirAsync(CancellationToken iptal = default) =>
        await _baglam.CariHesaplar
            .AsNoTracking()
            .Where(h => h.Bakiye > 0)
            .OrderByDescending(h => h.Bakiye)
            .ToListAsync(iptal);

    public async Task<IReadOnlyList<CariHareket>> HareketleriGetirAsync(Guid cariHesapId, DateOnly? baslangic = null, DateOnly? bitis = null, CancellationToken iptal = default)
    {
        var sorgu = _baglam.CariHareketler.AsNoTracking().Where(h => h.CariHesapId == cariHesapId);
        if (baslangic is { } ilkGun)
        {
            var ilk = TurkiyeSaati.GunBaslangiciUtc(ilkGun);
            sorgu = sorgu.Where(h => h.Tarih >= ilk);
        }
        if (bitis is { } sonGun)
        {
            var son = TurkiyeSaati.GunBaslangiciUtc(sonGun.AddDays(1));
            sorgu = sorgu.Where(h => h.Tarih < son);
        }
        return await sorgu.OrderBy(h => h.Tarih).ToListAsync(iptal);
    }

    public async Task EkleAsync(CariHesap hesap, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(hesap);
        await _baglam.CariHesaplar.AddAsync(hesap, iptal);
    }

    public Task GuncelleAsync(CariHesap hesap, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(hesap);
        _baglam.IzlenmiyorsaGuncelle(hesap);
        return Task.CompletedTask;
    }

    public async Task HareketEkleAsync(CariHareket hareket, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(hareket);
        await _baglam.CariHareketler.AddAsync(hareket, iptal);
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default) => _baglam.CakismayiCevirerekKaydetAsync(iptal);
}
