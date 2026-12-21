using Liganta.Core.Satislar;

namespace Liganta.Core.Receteler;

public sealed record TopluReceteOdemesi(Satis Satis, IReadOnlyList<Recete> Receteler, IReadOnlyList<FisSatiri> FisSatirlari)
{
    public decimal IlacToplami => Receteler.Sum(r => r.IlacToplami);

    public decimal KatilimToplami => Receteler.Sum(r => r.ToplamKatilimPayi);

    public decimal KurumToplami => Satis.Odemeler.Where(o => o.OdemeTipi == OdemeTipi.Kurum).Sum(o => o.Tutar);

    public decimal HastaninOdeyecegi => Satis.KalanTutar;
}

public sealed record FisSatiri(string EReceteNo, string Aciklama, decimal Tutar, decimal KatilimPayi);
