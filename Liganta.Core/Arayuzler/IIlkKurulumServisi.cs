using Liganta.Core.Kimlik;

namespace Liganta.Core.Arayuzler;

public interface IIlkKurulumServisi
{
    Task<bool> KurulumGerekliMiAsync(CancellationToken iptal = default);

    Task<IlkKurulumSonucu> KurAsync(IlkKurulumBilgisi bilgi, CancellationToken iptal = default);
}
