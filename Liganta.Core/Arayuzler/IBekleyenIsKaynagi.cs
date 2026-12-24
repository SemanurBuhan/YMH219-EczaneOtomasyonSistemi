using Liganta.Core.AnaSayfa;
using Liganta.Core.Kimlik;

namespace Liganta.Core.Arayuzler;

public interface IBekleyenIsKaynagi
{
    Yetki GerekliYetki { get; }

    Task<IlgilenilecekIs?> GetirAsync(CancellationToken iptal = default);
}
