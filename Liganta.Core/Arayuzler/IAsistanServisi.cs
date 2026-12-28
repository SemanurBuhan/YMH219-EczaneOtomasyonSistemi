using Liganta.Core.Asistan;
using Liganta.Core.Sut.Takip;

namespace Liganta.Core.Arayuzler;

public interface IAsistanServisi
{
    bool YapayZekaVarMi { get; }

    Task<AsistanYaniti> SorAsync(string? soru, AsistanSohbeti sohbet, CancellationToken iptal = default);

    Task<AsistanYaniti> AciklaAsync(UyariAciklamaIstegi istek, CancellationToken iptal = default);

    Task<SutOzeti> DuyuruOzetleAsync(SutDuyurusu duyuru, CancellationToken iptal = default);
}
