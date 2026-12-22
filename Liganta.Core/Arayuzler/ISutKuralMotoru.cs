using Liganta.Core.Sut;

namespace Liganta.Core.Arayuzler;

public interface ISutKuralMotoru
{
    IReadOnlyList<SutKurali> GecerliKurallariSec(IEnumerable<SutKurali> kurallar, DateOnly receteTarihi);

    ReceteKontrolSonucu KontrolEt(SutKontrolBaglami baglam, IEnumerable<SutKurali> kurallar);
}
