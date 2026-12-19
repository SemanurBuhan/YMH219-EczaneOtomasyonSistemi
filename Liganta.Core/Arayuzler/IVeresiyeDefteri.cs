using Liganta.Core.Satislar;

namespace Liganta.Core.Arayuzler;

public interface IVeresiyeDefteri
{
    Task VeresiyeDenetleAsync(Satis satis, decimal eklenecekTutar, CancellationToken iptal = default);

    Task BorcYazAsync(Satis satis, CancellationToken iptal = default);
}
