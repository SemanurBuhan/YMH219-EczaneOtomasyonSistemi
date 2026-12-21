using Liganta.Core.GidenKutusu;

namespace Liganta.Core.Arayuzler;

public interface IGidenKutusuServisi
{
    Task<GidenKutusuGonderimSonucu> BekleyenleriGonderAsync(bool zamaniBeklemeden = false, CancellationToken iptal = default);

    Task<int> BekleyenSayisiAsync(CancellationToken iptal = default);
}
