using Liganta.Core.MalKabul;

namespace Liganta.Core.Arayuzler;

public interface IMalKabulOturumu : IAsyncDisposable
{
    event EventHandler<MalKabulSatiriOlayBilgisi>? SatirArkaPlandaGuncellendi;

    IReadOnlyList<MalKabulSatiri> Satirlar { get; }

    MalKabulOzeti Ozet { get; }

    MalKabulSatiri Okut(string hamKarekod, decimal alisFiyati);

    Task TumuIsleninceyeKadarBekleAsync(CancellationToken iptal = default);
}
