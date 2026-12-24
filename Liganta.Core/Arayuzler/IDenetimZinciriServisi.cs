using Liganta.Core.Denetim;

namespace Liganta.Core.Arayuzler;

public interface IDenetimZinciriServisi
{
    Task<ZincirSonucu> DogrulaAsync(CancellationToken iptal = default);

    Task<bool> GunlukOzetiYazAsync(CancellationToken iptal = default);
}
