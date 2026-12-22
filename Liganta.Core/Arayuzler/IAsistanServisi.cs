using Liganta.Core.Asistan;

namespace Liganta.Core.Arayuzler;

public interface IAsistanServisi
{
    bool YapayZekaVarMi { get; }

    Task<AsistanYaniti> SorAsync(string? soru, AsistanSohbeti sohbet, CancellationToken iptal = default);

    Task<AsistanYaniti> AciklaAsync(UyariAciklamaIstegi istek, CancellationToken iptal = default);
}
