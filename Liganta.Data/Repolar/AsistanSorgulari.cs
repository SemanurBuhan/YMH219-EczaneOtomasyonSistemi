using Liganta.Core.Arayuzler;
using Liganta.Core.Asistan;
using Liganta.Core.Cariler;
using Liganta.Core.Metin;
using Liganta.Core.Receteler;
using Liganta.Core.Satislar;
using Liganta.Core.Sut.Takip;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public sealed class AsistanSorgulari : IAsistanSorgulari
{
    private readonly LigantaDbContext _baglam;

    public AsistanSorgulari(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task<IReadOnlyList<UrunStokSatiri>> UrunStokAraAsync(string aranan, int enFazla, CancellationToken iptal = default)
    {
        var kelimeler = (aranan ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (kelimeler.Length == 0 || enFazla <= 0)
        {
            return [];
        }
        var sorgu = _baglam.Urunler.AsNoTracking().Where(u => u.Aktif);
        List<(Guid Id, string Ad, int Kritik)> urunler;
        if (_baglam.Database.IsNpgsql())
        {
            foreach (var kelime in kelimeler)
            {
                var desen = "%" + LikeKacis(TurkceArama.Katla(kelime)) + "%";
                sorgu = sorgu.Where(u => EF.Functions.Like(LigantaDbContext.TurkceKatla(u.Ad), desen, "\\"));
            }
            urunler = (await sorgu.Select(u => new { u.Id, u.Ad, u.KritikStokSeviyesi }).ToListAsync(iptal))
                .Select(u => (u.Id, u.Ad, u.KritikStokSeviyesi)).ToList();
        }
        else
        {
            urunler = (await sorgu.Select(u => new { u.Id, u.Ad, u.KritikStokSeviyesi }).ToListAsync(iptal))
                .Where(u => kelimeler.All(k => TurkceArama.Iceriyor(u.Ad, k)))
                .Select(u => (u.Id, u.Ad, u.KritikStokSeviyesi)).ToList();
        }
        var secilenler = urunler.OrderBy(u => u.Ad, TurkceArama.Siralayici).Take(enFazla).ToList();
        var miktarlar = await MiktarlarAsync(secilenler.Select(u => u.Id).ToList(), iptal);
        return secilenler
            .Select(u => new UrunStokSatiri(u.Ad, miktarlar.GetValueOrDefault(u.Id), u.Kritik))
            .ToList();
    }

    public async Task<IReadOnlyList<UrunStokSatiri>> KritikStokAsync(CancellationToken iptal = default)
    {
        var urunler = await _baglam.Urunler.AsNoTracking()
            .Where(u => u.Aktif && u.KritikStokSeviyesi > 0)
            .Select(u => new { u.Id, u.Ad, u.KritikStokSeviyesi })
            .ToListAsync(iptal);
        var miktarlar = await MiktarlarAsync(urunler.Select(u => u.Id).ToList(), iptal);
        return urunler
            .Select(u => new UrunStokSatiri(u.Ad, miktarlar.GetValueOrDefault(u.Id), u.KritikStokSeviyesi))
            .Where(s => s.KritikMi && !s.TukendiMi)
            .OrderBy(s => s.Kutu)
            .ThenBy(s => s.Ad, TurkceArama.Siralayici)
            .ToList();
    }

    public Task<int> TukenenUrunSayisiAsync(CancellationToken iptal = default) =>
        _baglam.Urunler.CountAsync(u => u.Aktif && !_baglam.StokPartileri.Any(p => p.UrunId == u.Id && p.Miktar > 0), iptal);

    public async Task<IReadOnlyList<MiadSatiri>> MiadiYaklasanAsync(DateOnly sonTarih, CancellationToken iptal = default)
    {
        var satirlar = await _baglam.StokPartileri.AsNoTracking()
            .Where(p => p.Miktar > 0 && p.SonKullanmaTarihi <= sonTarih)
            .Join(_baglam.Urunler, p => p.UrunId, u => u.Id, (p, u) => new { u.Ad, p.Miktar, p.SonKullanmaTarihi })
            .OrderBy(x => x.SonKullanmaTarihi)
            .ToListAsync(iptal);
        return satirlar.Select(x => new MiadSatiri(x.Ad, x.Miktar, x.SonKullanmaTarihi)).ToList();
    }

    public async Task<SatisToplami> SatisToplamiAsync(DateTime baslangicUtc, DateTime bitisUtc, CancellationToken iptal = default)
    {
        var sorgu = Tamamlananlar(baslangicUtc, bitisUtc);
        var sayi = await sorgu.CountAsync(iptal);
        var ciro = sayi == 0 ? 0m : await sorgu.SumAsync(s => s.Toplam, iptal);
        return new SatisToplami(sayi, ciro);
    }

    public async Task<IReadOnlyList<CokSatanSatiri>> EnCokSatanlarAsync(DateTime baslangicUtc, DateTime bitisUtc, int enFazla, CancellationToken iptal = default)
    {
        if (enFazla <= 0)
        {
            return [];
        }
        var satislar = Tamamlananlar(baslangicUtc, bitisUtc).Select(s => s.Id);
        var satirlar = await _baglam.SatisKalemleri.AsNoTracking()
            .Where(k => satislar.Contains(k.SatisId))
            .GroupBy(k => k.UrunAdi)
            .Select(g => new { Ad = g.Key, Adet = g.Sum(k => k.Miktar) })
            .OrderByDescending(x => x.Adet)
            .ThenBy(x => x.Ad)
            .Take(enFazla)
            .ToListAsync(iptal);
        return satirlar.Select(x => new CokSatanSatiri(x.Ad, x.Adet)).ToList();
    }

    public async Task<ReceteSayilari> ReceteSayilariAsync(DateTime baslangicUtc, DateTime bitisUtc, CancellationToken iptal = default)
    {
        var gruplar = await _baglam.Receteler.AsNoTracking()
            .Where(r => r.SonIslemZamani >= baslangicUtc && r.SonIslemZamani < bitisUtc)
            .GroupBy(r => r.Durum)
            .Select(g => new { Durum = g.Key, Sayi = g.Count() })
            .ToListAsync(iptal);
        int Say(ReceteDurumu durum) => gruplar.FirstOrDefault(g => g.Durum == durum)?.Sayi ?? 0;
        return new ReceteSayilari(Say(ReceteDurumu.Karsilandi), Say(ReceteDurumu.GidenKutusunda), Say(ReceteDurumu.Reddedildi));
    }

    public Task<int> GidenKutusundakiReceteSayisiAsync(CancellationToken iptal = default) =>
        _baglam.Receteler.CountAsync(r => r.Durum == ReceteDurumu.GidenKutusunda, iptal);

    public Task<int> HastaSayisiAsync(CancellationToken iptal = default) =>
        _baglam.Hastalar.CountAsync(h => h.Aktif, iptal);

    public async Task<VeresiyeToplami> VeresiyeToplamiAsync(CancellationToken iptal = default)
    {
        var borclar = _baglam.CariHesaplar.AsNoTracking().Where(c => c.Tur == CariHesapTuru.Hasta && c.Bakiye > 0);
        var sayi = await borclar.CountAsync(iptal);
        var toplam = sayi == 0 ? 0m : await borclar.SumAsync(c => c.Bakiye, iptal);
        return new VeresiyeToplami(sayi, toplam);
    }

    public async Task<IReadOnlyList<SutDuyurusu>> SutDuyurulariAsync(DateTime kararBaslangicUtc, CancellationToken iptal = default) =>
        await _baglam.SutDuyurulari.AsNoTracking()
            .Where(d => d.Durum == SutDuyuruDurumu.Bekliyor || d.KararZamani >= kararBaslangicUtc)
            .OrderByDescending(d => d.YayinTarihi)
            .ThenBy(d => d.KaynakNo)
            .ToListAsync(iptal);

    public async Task<IReadOnlyList<string>> HastaAdlariAsync(CancellationToken iptal = default) =>
        await _baglam.Hastalar.AsNoTracking().Select(h => h.AdSoyad).ToListAsync(iptal);

    private IQueryable<Satis> Tamamlananlar(DateTime baslangicUtc, DateTime bitisUtc) =>
        _baglam.Satislar.AsNoTracking().Where(s => s.Durum == SatisDurumu.Tamamlandi && s.Tarih >= baslangicUtc && s.Tarih < bitisUtc);

    private async Task<Dictionary<Guid, int>> MiktarlarAsync(IReadOnlyCollection<Guid> urunler, CancellationToken iptal)
    {
        if (urunler.Count == 0)
        {
            return [];
        }
        return await _baglam.StokPartileri.AsNoTracking()
            .Where(p => p.Miktar > 0 && urunler.Contains(p.UrunId))
            .GroupBy(p => p.UrunId)
            .Select(g => new { UrunId = g.Key, Toplam = g.Sum(p => p.Miktar) })
            .ToDictionaryAsync(x => x.UrunId, x => x.Toplam, iptal);
    }

    private static string LikeKacis(string metin) =>
        metin.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal);
}
