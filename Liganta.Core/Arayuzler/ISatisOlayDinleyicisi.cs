using Liganta.Core.Satislar;

namespace Liganta.Core.Arayuzler;

public interface ISatisOlayDinleyicisi
{
    Task SatisTamamlandiAsync(Satis satis, CancellationToken iptal = default);
}
