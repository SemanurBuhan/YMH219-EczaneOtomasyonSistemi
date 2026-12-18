using Liganta.Core.DisSistemler;

namespace Liganta.Core.Arayuzler;

public interface IPosServisi
{
    string CihazAdi { get; }

    Task<PosSonucu> OdemeCekAsync(PosIstegi istek, CancellationToken iptal = default);
}
