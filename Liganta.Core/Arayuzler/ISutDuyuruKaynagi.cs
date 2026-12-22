using Liganta.Core.Sut.Takip;

namespace Liganta.Core.Arayuzler;

public interface ISutDuyuruKaynagi
{
    bool OrnekMi { get; }

    Task<IReadOnlyList<SutDuyuruTaslagi>> DuyurulariGetirAsync(DateOnly bugun, CancellationToken iptal = default);
}
