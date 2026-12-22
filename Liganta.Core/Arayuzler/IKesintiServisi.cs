using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;

namespace Liganta.Core.Arayuzler;

public interface IKesintiServisi
{
    Task<KesintiKaydi> KaydetAsync(KesintiGirdisi girdi, CancellationToken iptal = default);

    Task<IReadOnlyList<KesintiSatiri>> SonKesintileriGetirAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<KuralOnerisi>> OnerileriGetirAsync(CancellationToken iptal = default);
}
