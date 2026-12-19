using Liganta.Core.Satislar;

namespace Liganta.Core.Arayuzler;

public interface IYarimSatisServisi
{
    Task<AskidakiKutuSonucu> AskidakiKutulariBirakAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<YarimKalanSatis>> YarimKalanSatislariGetirAsync(CancellationToken iptal = default);
}
