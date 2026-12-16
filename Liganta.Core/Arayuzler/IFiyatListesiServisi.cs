using Liganta.Core.Fiyatlar;

namespace Liganta.Core.Arayuzler;

public interface IFiyatListesiServisi
{
    Task<FiyatKarsilastirmaSonucu> KarsilastirAsync(IReadOnlyList<FiyatListesiSatiri> liste, CancellationToken iptal = default);

    Task<FiyatUygulamaSonucu> UygulaAsync(IReadOnlyCollection<FiyatDegisikligi> onaylananlar, CancellationToken iptal = default);
}
