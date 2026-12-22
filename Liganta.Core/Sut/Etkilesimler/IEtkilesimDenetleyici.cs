namespace Liganta.Core.Sut.Etkilesimler;

public interface IEtkilesimDenetleyici
{
    IReadOnlyList<EtkilesimBulgusu> Denetle(SutKontrolBaglami baglam);
}
