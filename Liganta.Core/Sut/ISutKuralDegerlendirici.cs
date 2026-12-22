using Liganta.Core.Receteler;

namespace Liganta.Core.Sut;

public interface ISutKuralDegerlendirici
{
    SutKuralTipi Tip { get; }

    KuralBulgusu Degerlendir(SutKurali kural, ReceteKalemi kalem, SutKontrolBaglami baglam);
}
