using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;

namespace Liganta.Core.Arayuzler;

public interface IKesintiRepository
{
    Task<Guid?> ReceteIdBulAsync(string eReceteNo, CancellationToken iptal = default);

    Task<bool> KuralVarMiAsync(Guid kuralId, CancellationToken iptal = default);

    Task EkleAsync(KesintiKaydi kayit, CancellationToken iptal = default);

    Task<IReadOnlyList<KesintiSatiri>> TarihtenSonrakileriGetirAsync(DateOnly baslangic, CancellationToken iptal = default);

    Task KaydetAsync(CancellationToken iptal = default);
}
