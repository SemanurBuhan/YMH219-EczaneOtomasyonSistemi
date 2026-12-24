using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler.EReceteUretimi;
using Liganta.Core.Hastalar;
using Liganta.Core.Stok;
using Liganta.Core.Sut;
using Liganta.Core.Urunler;
using Liganta.Data.Demo;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public sealed class EReceteUretimKaynagi : IEReceteUretimKaynagi
{
    private readonly IDbContextFactory<LigantaDbContext> _fabrika;
    private readonly ITcKoruyucu _tcKoruyucu;

    public EReceteUretimKaynagi(IDbContextFactory<LigantaDbContext> fabrika, ITcKoruyucu tcKoruyucu)
    {
        ArgumentNullException.ThrowIfNull(fabrika);
        ArgumentNullException.ThrowIfNull(tcKoruyucu);
        _fabrika = fabrika;
        _tcKoruyucu = tcKoruyucu;
    }

    public async Task<IReadOnlyList<UretimIlaci>> StoktakiIlaclarAsync(DateOnly bugun, CancellationToken iptal = default)
    {
        await using var baglam = await _fabrika.CreateDbContextAsync(iptal);
        var stoktakiUrunler = baglam.KarekodKutulari
            .Where(k => k.Durum == KarekodKutuDurumu.Stokta && k.SonKullanmaTarihi >= bugun)
            .Join(baglam.StokPartileri, k => k.StokPartisiId, p => p.Id, (k, p) => p.UrunId);
        var ilaclar = await baglam.Urunler.OfType<Ilac>()
            .AsNoTracking()
            .Where(i => i.Aktif && i.SatisFiyati <= DemoStokPlani.PahaliIlacSiniri && stoktakiUrunler.Contains(i.Id))
            .ToListAsync(iptal);
        return ilaclar.Select(i => new UretimIlaci(i.Id, i.Ad, i.EtkenMadde, i.AtcKodu, i.ReceteTuru)).ToList();
    }

    public async Task<IReadOnlyList<UretimHastasi>> HastalarAsync(CancellationToken iptal = default)
    {
        await using var baglam = await _fabrika.CreateDbContextAsync(iptal);
        var hastalar = await new HastaRepository(baglam, _tcKoruyucu).TumunuGetirAsync(500, iptal);
        return hastalar.Where(h => h.Aktif).Select(h => new UretimHastasi(h.Id, h.AdSoyad, h.TcKimlikNo?.Deger, h.DogumTarihi, EReceteUretici.CinsiyetTahmini(h.AdSoyad))).ToList();
    }

    public async Task<IReadOnlyList<SutKurali>> KurallarAsync(DateOnly tarih, CancellationToken iptal = default)
    {
        await using var baglam = await _fabrika.CreateDbContextAsync(iptal);
        return await new SutKuralRepository(baglam).TarihteGecerliKurallariGetirAsync(tarih, iptal);
    }

    public async Task<IReadOnlyList<GecmisIlac>> GecmisAsync(Guid hastaId, DateOnly tarih, CancellationToken iptal = default)
    {
        await using var baglam = await _fabrika.CreateDbContextAsync(iptal);
        var receteler = await new ReceteRepository(baglam).HastaninReceteleriAsync(hastaId, SutKontrolServisi.GecmisBaslangici(tarih), iptal);
        return SutKontrolServisi.GecmisOlustur(receteler);
    }
}
