using Liganta.Core.Arayuzler;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

public class KesintiRepository : IKesintiRepository
{
    private readonly LigantaDbContext _baglam;

    public KesintiRepository(LigantaDbContext baglam)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        _baglam = baglam;
    }

    public async Task<Guid?> ReceteIdBulAsync(string eReceteNo, CancellationToken iptal = default) =>
        await _baglam.Receteler.AsNoTracking()
            .Where(r => r.EReceteNo == eReceteNo)
            .OrderByDescending(r => r.Tarih)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync(iptal);

    public Task<bool> KuralVarMiAsync(Guid kuralId, CancellationToken iptal = default) =>
        _baglam.SutKurallari.AnyAsync(k => k.Id == kuralId, iptal);

    public Task EkleAsync(KesintiKaydi kayit, CancellationToken iptal = default)
    {
        _baglam.KesintiKayitlari.Add(kayit);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<KesintiSatiri>> TarihtenSonrakileriGetirAsync(DateOnly baslangic, CancellationToken iptal = default) =>
        await (from k in _baglam.KesintiKayitlari.AsNoTracking()
               where k.Tarih >= baslangic
               join r in _baglam.Receteler.AsNoTracking() on k.ReceteId equals r.Id into receteler
               from r in receteler.DefaultIfEmpty()
               join s in _baglam.SutKurallari.AsNoTracking() on k.IlgiliSutKuraliId equals s.Id into kurallar
               from s in kurallar.DefaultIfEmpty()
               orderby k.Tarih descending, k.KayitZamani descending
               select new KesintiSatiri(k.Id, k.Tarih, k.Tutar, k.SgkGerekcesi, r != null ? r.EReceteNo : null, k.IlgiliSutKuraliId,
                   s != null ? s.Kod : null, s != null ? s.Tip : null, k.ItirazDurumu))
            .ToListAsync(iptal);

    public Task KaydetAsync(CancellationToken iptal = default) => _baglam.CakismayiCevirerekKaydetAsync(iptal);
}
