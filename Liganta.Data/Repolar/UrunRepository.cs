using Liganta.Core.Arayuzler;
using Liganta.Core.Metin;
using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class UrunRepository : IUrunRepository
{
    private readonly LigantaDbContext _baglam;

    public UrunRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public Task<Urun?> GetirAsync(Guid id, CancellationToken iptal = default) =>
        _baglam.Urunler.FirstOrDefaultAsync(u => u.Id == id, iptal);

    public Task<Urun?> BarkodlaBulAsync(Barkod barkod, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(barkod);
        var gtin14 = new Barkod(barkod.Gtin14);
        var kisaBicim = gtin14.Deger[0] == '0' ? new Barkod(gtin14.Deger[1..]) : gtin14;
        return _baglam.Urunler.FirstOrDefaultAsync(
            u => u.Barkod == barkod || u.Barkod == gtin14 || u.Barkod == kisaBicim,
            iptal);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> AdlariGetirAsync(IReadOnlyCollection<Guid> idler, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(idler);
        if (idler.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }
        var liste = idler.Distinct().ToList();
        return await _baglam.Urunler
            .AsNoTracking()
            .Where(u => liste.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Ad, iptal);
    }

    public async Task<IReadOnlyList<Urun>> AdaGoreAraAsync(string arananMetin, int enFazla = 50, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(arananMetin) || enFazla <= 0)
        {
            return [];
        }
        List<Urun> bulunanlar;
        if (_baglam.Database.IsNpgsql())
        {
            var desen = "%" + LikeKacis(TurkceArama.Katla(arananMetin.Trim())) + "%";
            bulunanlar = await _baglam.Urunler
                .Where(u => EF.Functions.Like(LigantaDbContext.TurkceKatla(u.Ad), desen, "\\"))
                .ToListAsync(iptal);
        }
        else
        {
            bulunanlar = (await _baglam.Urunler.ToListAsync(iptal)).Where(u => TurkceArama.Iceriyor(u.Ad, arananMetin)).ToList();
        }
        return bulunanlar.OrderBy(u => u.Ad, TurkceArama.Siralayici).Take(enFazla).ToList();
    }

    private static string LikeKacis(string metin) =>
        metin.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal);

    public async Task<IReadOnlyList<Urun>> ListeleAsync(bool sadeceAktifler = true, CancellationToken iptal = default)
    {
        var sorgu = _baglam.Urunler.AsNoTracking();
        if (sadeceAktifler)
        {
            sorgu = sorgu.Where(u => u.Aktif);
        }
        var urunler = await sorgu.ToListAsync(iptal);
        return urunler.OrderBy(u => u.Ad, TurkceArama.Siralayici).ToList();
    }

    public async Task EkleAsync(Urun urun, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(urun);
        await _baglam.Urunler.AddAsync(urun, iptal);
    }

    public Task GuncelleAsync(Urun urun, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(urun);
        _baglam.IzlenmiyorsaGuncelle(urun);
        return Task.CompletedTask;
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default) => _baglam.SaveChangesAsync(iptal);
}
