using Liganta.Core.Sut.Takip;

namespace Liganta.Core.Arayuzler;

public interface ISutDuyuruKaynagi
{
    bool OrnekMi { get; }

    Task<IReadOnlyList<SutDuyuruTaslagi>> DuyurulariGetirAsync(DateOnly bugun, CancellationToken iptal = default);

    Task<IReadOnlyList<SutDuyuruTaslagi>> SiradakileriGetirAsync(DateOnly bugun, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<SutDuyuruTaslagi>>([]);
}
