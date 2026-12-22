using Liganta.Core.Arayuzler;
using Liganta.Core.Receteler;

namespace Liganta.Core.Sut;

public sealed class SutKontrolServisi : ISutKontrolServisi
{
    private readonly ISutKuralRepository _kurallar;
    private readonly IReceteRepository _receteler;
    private readonly ISutKuralMotoru _motor;

    public SutKontrolServisi(ISutKuralRepository kurallar, IReceteRepository receteler, ISutKuralMotoru motor)
    {
        ArgumentNullException.ThrowIfNull(kurallar);
        ArgumentNullException.ThrowIfNull(receteler);
        ArgumentNullException.ThrowIfNull(motor);
        _kurallar = kurallar;
        _receteler = receteler;
        _motor = motor;
    }

    public async Task<ReceteKontrolSonucu> KontrolEtAsync(Recete recete, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(recete);
        iptal.ThrowIfCancellationRequested();
        var kurallar = await _kurallar.TarihteGecerliKurallariGetirAsync(recete.Tarih, iptal);
        var raporIdleri = recete.Kalemler.Where(k => k.RaporId is not null).Select(k => k.RaporId!.Value).Distinct().ToList();
        var raporlar = raporIdleri.Count == 0 ? [] : await _receteler.RaporlariGetirAsync(raporIdleri, iptal);
        var gecmis = await GecmisiGetirAsync(recete, iptal);
        iptal.ThrowIfCancellationRequested();
        return _motor.KontrolEt(new SutKontrolBaglami(recete, raporlar, gecmis), kurallar);
    }

    private async Task<IReadOnlyList<GecmisIlac>> GecmisiGetirAsync(Recete recete, CancellationToken iptal)
    {
        var baslangic = recete.Tarih.AddDays(-SutKontrolBaglami.GecmisGunSayisi - 1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var receteler = await _receteler.HastaninReceteleriAsync(recete.HastaId, baslangic, iptal);
        return receteler
            .Where(r => r.Id != recete.Id && r.Durum is ReceteDurumu.Karsilandi or ReceteDurumu.GidenKutusunda)
            .SelectMany(r => r.Kalemler.Select(k => new GecmisIlac(r.Tarih, k.IlacAdi, k.EtkenMadde, k.AtcKodu, k.KutuAdedi, k.KullanimSuresiGun, r.ReceteTuru)))
            .ToList();
    }
}
