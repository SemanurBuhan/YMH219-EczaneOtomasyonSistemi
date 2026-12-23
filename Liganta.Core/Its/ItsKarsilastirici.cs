using Liganta.Core.Stok;

namespace Liganta.Core.Its;

public static class ItsKarsilastirici
{
    public const string BilinmeyenUrun = "Ürün kartı yok";

    public static IReadOnlyList<ItsFarki> Karsilastir(
        IEnumerable<YerelKutu> yerel,
        IEnumerable<ItsKutuKaydi> its,
        IReadOnlySet<Guid>? siradakiKutular = null,
        IReadOnlyDictionary<string, (Guid Id, string Ad)>? urunler = null)
    {
        ArgumentNullException.ThrowIfNull(yerel);
        ArgumentNullException.ThrowIfNull(its);
        var itsKayitlari = its
            .GroupBy(k => (k.Gtin, k.SeriNo))
            .ToDictionary(g => g.Key, g => g.Last());
        var farklar = new List<ItsFarki>();
        foreach (var kutu in yerel)
        {
            ItsKutuDurumu? itsDurumu = itsKayitlari.Remove((kutu.Gtin, kutu.SeriNo), out var kayit) ? kayit.Durum : null;
            if (FarkTuru(kutu.Durum, itsDurumu) is { } tur)
            {
                farklar.Add(new ItsFarki(tur, kutu.KutuId, kutu.UrunId, kutu.UrunAdi, kutu.Gtin, kutu.SeriNo, kutu.PartiNo, kutu.SonKullanmaTarihi,
                    siradakiKutular?.Contains(kutu.KutuId) ?? false));
            }
        }
        foreach (var kayit in itsKayitlari.Values.Where(k => k.Durum == ItsKutuDurumu.Eczanede))
        {
            var urun = urunler is not null && urunler.TryGetValue(kayit.Gtin, out var bulunan) ? bulunan : (Id: (Guid?)null, Ad: BilinmeyenUrun);
            farklar.Add(new ItsFarki(ItsFarkTuru.StokKaydiYok, null, urun.Id, urun.Ad, kayit.Gtin, kayit.SeriNo, kayit.PartiNo, kayit.SonKullanmaTarihi));
        }
        return farklar.OrderBy(f => f.Tur).ThenBy(f => f.UrunAdi, StringComparer.CurrentCulture).ThenBy(f => f.SeriNo, StringComparer.Ordinal).ToList();
    }

    private static ItsFarkTuru? FarkTuru(KarekodKutuDurumu yerel, ItsKutuDurumu? its) => (yerel, its) switch
    {
        (KarekodKutuDurumu.Stokta, ItsKutuDurumu.Satildi) => ItsFarkTuru.SatisTusunaBasilmamis,
        (KarekodKutuDurumu.Stokta, ItsKutuDurumu.Deaktif) => ItsFarkTuru.DeaktifKutuStokta,
        (KarekodKutuDurumu.Stokta, null) => ItsFarkTuru.AlimBildirilmemis,
        (KarekodKutuDurumu.Satildi, ItsKutuDurumu.Eczanede) => ItsFarkTuru.SatisBildirilmemis,
        (KarekodKutuDurumu.ImhaEdildi, ItsKutuDurumu.Eczanede) => ItsFarkTuru.DeaktivasyonBildirilmemis,
        _ => null
    };
}
