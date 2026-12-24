using Liganta.Core.Arayuzler;
using Liganta.Core.Its;
using Liganta.Core.StokDosyasi;
using Liganta.Core.Urunler;
using Liganta.Data.Isler;
using Liganta.Data.Its;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public sealed class StokDosyasiRepository : IStokDosyasiRepository
{
    private readonly LigantaDbContext _baglam;

    public StokDosyasiRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task<StokDosyasiMevcutKayitlar> MevcutlariGetirAsync(CancellationToken iptal = default)
    {
        var urunler = await _baglam.Urunler.AsNoTracking().ToListAsync(iptal);
        var partiler = await _baglam.StokPartileri.AsNoTracking().Select(p => new { p.UrunId, p.PartiNo, p.SonKullanmaTarihi }).ToListAsync(iptal);
        var kutular = await _baglam.KarekodKutulari.AsNoTracking().Select(k => new { k.Gtin, k.SeriNo }).ToListAsync(iptal);
        return new StokDosyasiMevcutKayitlar(
            urunler.GroupBy(u => u.Barkod.Gtin14).ToDictionary(g => g.Key, g => new KayitliUrun(g.First().Id, g.First().Ad, g.First() is Ilac)),
            partiler.Select(p => (p.UrunId, p.PartiNo, p.SonKullanmaTarihi)).ToHashSet(),
            kutular.Select(k => (k.Gtin.Gtin14, k.SeriNo)).ToHashSet());
    }

    public async Task KaydetAsync(StokDosyasiKayitlari kayitlar, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(kayitlar);
        var otomatik = _baglam.ChangeTracker.AutoDetectChangesEnabled;
        _baglam.ChangeTracker.AutoDetectChangesEnabled = false;
        try
        {
            _baglam.Urunler.AddRange(kayitlar.Urunler);
            _baglam.StokPartileri.AddRange(kayitlar.Partiler);
            _baglam.KarekodKutulari.AddRange(kayitlar.Kutular);
            _baglam.StokHareketleri.AddRange(kayitlar.Hareketler);
            var bilinenler = (await _baglam.ItsSimulatorKutulari.AsNoTracking().Select(k => new { k.Gtin, k.SeriNo }).ToListAsync(iptal))
                .Select(k => (k.Gtin, k.SeriNo))
                .ToHashSet();
            _baglam.ItsSimulatorKutulari.AddRange(kayitlar.Kutular
                .Where(k => !bilinenler.Contains((k.Gtin.Gtin14, k.SeriNo)))
                .Select(k => new ItsSimulatorKutusu(new ItsKutuKaydi(k.Gtin.Gtin14, k.SeriNo, k.PartiNo, k.SonKullanmaTarihi, ItsKutuDurumu.Eczanede))));
            await _baglam.SaveChangesAsync(iptal);
            await TabloIstatistikleri.YenileAsync(_baglam, iptal);
        }
        finally
        {
            _baglam.ChangeTracker.AutoDetectChangesEnabled = otomatik;
            _baglam.ChangeTracker.Clear();
        }
    }
}
