using Liganta.Core.Karekod;

namespace Liganta.Core.Arayuzler;

public interface IDemoKarekodServisi
{
    Task<string?> SatisIcinOnerAsync(CancellationToken iptal = default);

    Task<DemoKutu?> MalKabulIcinUretAsync(CancellationToken iptal = default);
}
