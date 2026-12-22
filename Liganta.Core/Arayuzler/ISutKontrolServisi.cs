using Liganta.Core.Receteler;
using Liganta.Core.Sut;

namespace Liganta.Core.Arayuzler;

public interface ISutKontrolServisi
{
    Task<ReceteKontrolSonucu> KontrolEtAsync(Recete recete, CancellationToken iptal = default);
}
