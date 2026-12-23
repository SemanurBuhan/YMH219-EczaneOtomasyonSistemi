using Liganta.Core.Its;
using Liganta.Core.Stok;

namespace Liganta.Core.Arayuzler;

public interface IItsBildirimKuyrugu
{
    Task EkleAsync(KarekodKutu kutu, ItsBildirimTuru tur, CancellationToken iptal = default);

    Task<ItsGonderimSonucu> BekleyenleriGonderAsync(CancellationToken iptal = default);
}
