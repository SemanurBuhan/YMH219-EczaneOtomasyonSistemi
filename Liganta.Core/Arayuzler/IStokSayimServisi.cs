using Liganta.Core.Sayim;

namespace Liganta.Core.Arayuzler;

public interface IStokSayimServisi
{
    Task<StokSayimi> SayimBaslatAsync(IEnumerable<Guid>? urunIdler = null, CancellationToken iptal = default);

    Task<SayimUygulamaSonucu> SayimiUygulaAsync(StokSayimi sayim, CancellationToken iptal = default);
}
