using Liganta.Core.Urunler;

namespace Liganta.Core.Receteler;

public static class KatilimPayiHesaplayici
{
    public static KatilimPayiHesabi Hesapla(Recete recete, IReadOnlyCollection<Rapor> raporlar)
    {
        ArgumentNullException.ThrowIfNull(recete);
        ArgumentNullException.ThrowIfNull(raporlar);
        var raporSozlugu = raporlar.ToDictionary(r => r.Id);
        var kalemler = recete.Kalemler.Select(k =>
        {
            var gecerliRaporlu = k.RaporId is { } id && raporSozlugu.TryGetValue(id, out var rapor) && rapor.HastaId == recete.HastaId && rapor.GecerliMi(recete.Tarih);
            var oran = KatilimPayiKurallari.IlacOrani(recete.KatilimStatusu, gecerliRaporlu);
            return new KalemKatilimi(k.Id, k.IlacAdi, k.IlacTutari, oran, gecerliRaporlu, Para.Kurusa(k.IlacTutari * oran));
        }).ToList();

        var ilacToplami = recete.IlacToplami;
        var ilacKatilimi = kalemler.Sum(k => k.KatilimPayi);
        var receteBasi = KatilimPayiKurallari.ReceteBasiPay(recete.KatilimStatusu, recete.Kalemler.Count);
        receteBasi = Math.Max(0, Math.Min(receteBasi, ilacToplami - ilacKatilimi));
        return new KatilimPayiHesabi(recete.Id, recete.KatilimStatusu, kalemler, receteBasi, ilacToplami);
    }
}
