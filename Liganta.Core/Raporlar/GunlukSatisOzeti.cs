using Liganta.Core.Urunler;

namespace Liganta.Core.Raporlar;

public sealed record GunlukSatisOzeti(
    DateOnly Gun,
    int SatisSayisi,
    int ReceteliSayisi,
    decimal Nakit,
    decimal Kart,
    decimal Veresiye,
    decimal Kurum,
    decimal Toplam)
{
    public decimal Ortalama => SatisSayisi == 0 ? 0m : Para.Kurusa(Toplam / SatisSayisi);

    public static GunlukSatisOzeti Olustur(DateOnly gun, IReadOnlyCollection<SatisRaporKaydi> satislar)
    {
        ArgumentNullException.ThrowIfNull(satislar);
        return new GunlukSatisOzeti(
            gun,
            satislar.Count,
            satislar.Count(s => s.Receteli),
            satislar.Sum(s => s.Nakit),
            satislar.Sum(s => s.Kart),
            satislar.Sum(s => s.Veresiye),
            satislar.Sum(s => s.Kurum),
            satislar.Sum(s => s.Toplam));
    }
}
