using Liganta.Core.Its;

namespace Liganta.Core.Arayuzler;

public interface IItsServisi
{
    string SistemAdi { get; }

    Task<IReadOnlyList<ItsKutuKaydi>> EczaneKutulariniGetirAsync(CancellationToken iptal = default);

    Task<ItsBildirimYaniti> BildirAsync(ItsBildirimIstegi istek, CancellationToken iptal = default);
}
