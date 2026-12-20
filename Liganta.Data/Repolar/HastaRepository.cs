using Liganta.Core.Arayuzler;
using Liganta.Core.Hastalar;
using Liganta.Core.Metin;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class HastaRepository : IHastaRepository
{
    private readonly LigantaDbContext _baglam;
    private readonly ITcKoruyucu _tcKoruyucu;

    public HastaRepository(LigantaDbContext baglam, ITcKoruyucu tcKoruyucu)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        ArgumentNullException.ThrowIfNull(tcKoruyucu);
        _baglam = baglam;
        _tcKoruyucu = tcKoruyucu;
    }

    public async Task<Hasta?> GetirAsync(Guid hastaId, CancellationToken iptal = default) =>
        TcCoz(await _baglam.Hastalar.FirstOrDefaultAsync(h => h.Id == hastaId, iptal));

    public async Task<Hasta?> TcIleBulAsync(TcKimlikNo tcKimlikNo, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(tcKimlikNo);
        var ozet = _tcKoruyucu.Ozet(tcKimlikNo);
        return TcCoz(await _baglam.Hastalar.FirstOrDefaultAsync(h => h.TcOzeti == ozet, iptal));
    }

    public async Task<IReadOnlyList<Hasta>> TumunuGetirAsync(int enFazla = 500, CancellationToken iptal = default)
    {
        var liste = await _baglam.Hastalar.AsNoTracking().OrderByDescending(h => h.Aktif).ThenBy(h => h.AdSoyad).Take(Math.Max(1, enFazla)).ToListAsync(iptal);
        foreach (var hasta in liste)
        {
            TcCoz(hasta);
        }
        return liste.OrderByDescending(h => h.Aktif).ThenBy(h => h.AdSoyad, TurkceArama.Siralayici).ToList();
    }

    public Task<int> SayAsync(CancellationToken iptal = default) => _baglam.Hastalar.CountAsync(iptal);

    public async Task<IReadOnlyList<Hasta>> AraAsync(string metin, int enFazla = 50, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(metin) || enFazla <= 0)
        {
            return [];
        }
        var temiz = metin.Trim();
        var sorgu = _baglam.Hastalar.AsNoTracking();
        List<Hasta> bulunanlar;
        if (TcKimlikNo.TryOlustur(temiz, out var tc, out _))
        {
            var ozet = _tcKoruyucu.Ozet(tc!);
            bulunanlar = await sorgu.Where(h => h.TcOzeti == ozet).ToListAsync(iptal);
        }
        else if (TelefonMu(temiz, out var telefon))
        {
            bulunanlar = await sorgu.Where(h => h.Telefon == telefon).ToListAsync(iptal);
        }
        else if (_baglam.Database.IsNpgsql())
        {
            var desen = "%" + LikeKacis(TurkceArama.Katla(temiz)) + "%";
            bulunanlar = await sorgu
                .Where(h => EF.Functions.Like(LigantaDbContext.TurkceKatla(h.AdSoyad), desen, "\\"))
                .ToListAsync(iptal);
        }
        else
        {
            bulunanlar = (await sorgu.ToListAsync(iptal)).Where(h => TurkceArama.Iceriyor(h.AdSoyad, temiz)).ToList();
        }
        foreach (var hasta in bulunanlar)
        {
            TcCoz(hasta);
        }
        return bulunanlar
            .OrderByDescending(h => h.Aktif)
            .ThenBy(h => h.AdSoyad, TurkceArama.Siralayici)
            .Take(enFazla)
            .ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, string>> AdlariGetirAsync(IReadOnlyCollection<Guid> hastaIdler, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(hastaIdler);
        if (hastaIdler.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }
        var liste = hastaIdler.Distinct().ToList();
        return await _baglam.Hastalar
            .AsNoTracking()
            .Where(h => liste.Contains(h.Id))
            .ToDictionaryAsync(h => h.Id, h => h.AdSoyad, iptal);
    }

    public async Task EkleAsync(Hasta hasta, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(hasta);
        TcKoru(hasta);
        await _baglam.Hastalar.AddAsync(hasta, iptal);
    }

    public Task GuncelleAsync(Hasta hasta, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(hasta);
        TcKoru(hasta);
        _baglam.IzlenmiyorsaGuncelle(hasta);
        return Task.CompletedTask;
    }

    public Task<int> KaydetAsync(CancellationToken iptal = default) => _baglam.CakismayiCevirerekKaydetAsync(iptal);

    private void TcKoru(Hasta hasta)
    {
        if (hasta.TcKimlikNo is { } tc)
        {
            hasta.TcKorumasiAta(_tcKoruyucu.Ozet(tc), _tcKoruyucu.Sifrele(tc));
        }
        else
        {
            hasta.TcKorumasiAta(null, null);
        }
    }

    private Hasta? TcCoz(Hasta? hasta)
    {
        if (hasta is { TcSifreli: { } sifreli, TcKimlikNo: null })
        {
            hasta.TcKimlikNoYukle(_tcKoruyucu.Coz(sifreli));
        }
        return hasta;
    }

    private static bool TelefonMu(string metin, out TelefonNumarasi? telefon)
    {
        telefon = null;
        if (metin.Any(char.IsLetter))
        {
            return false;
        }
        try
        {
            telefon = TelefonNumarasi.Olustur(metin);
            return true;
        }
        catch (HastaHatasi)
        {
            return false;
        }
    }

    private static string LikeKacis(string metin) =>
        metin.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal);
}
