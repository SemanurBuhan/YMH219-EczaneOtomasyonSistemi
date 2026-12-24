using Liganta.Core.Arayuzler;
using Liganta.Core.Karekod;

namespace Liganta.UI.Ekranlar.MalKabul;

public interface IMalKabulOturumUretici
{
    IMalKabulOturumu Uret();

    Task<DemoKutu?> DemoKutuUretAsync(CancellationToken iptal = default);
}
