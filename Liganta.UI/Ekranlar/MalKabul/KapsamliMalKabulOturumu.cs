using Liganta.Core.Arayuzler;
using Liganta.Core.MalKabul;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Ekranlar.MalKabul;

public sealed class KapsamliMalKabulOturumu : IMalKabulOturumu
{
    private readonly AsyncServiceScope _kapsam;
    private readonly IMalKabulOturumu _ic;

    public KapsamliMalKabulOturumu(AsyncServiceScope kapsam, IMalKabulOturumu ic)
    {
        ArgumentNullException.ThrowIfNull(ic);
        _kapsam = kapsam;
        _ic = ic;
        _ic.SatirArkaPlandaGuncellendi += IcOlayGeldi;
    }

    public event EventHandler<MalKabulSatiriOlayBilgisi>? SatirArkaPlandaGuncellendi;

    public IReadOnlyList<MalKabulSatiri> Satirlar => _ic.Satirlar;

    public MalKabulOzeti Ozet => _ic.Ozet;

    public MalKabulSatiri Okut(string hamKarekod, decimal alisFiyati) => _ic.Okut(hamKarekod, alisFiyati);

    public Task TumuIsleninceyeKadarBekleAsync(CancellationToken iptal = default) => _ic.TumuIsleninceyeKadarBekleAsync(iptal);

    public async ValueTask DisposeAsync()
    {
        _ic.SatirArkaPlandaGuncellendi -= IcOlayGeldi;
        try
        {
            await _ic.DisposeAsync();
        }
        finally
        {
            await _kapsam.DisposeAsync();
        }
    }

    private void IcOlayGeldi(object? gonderen, MalKabulSatiriOlayBilgisi e) => SatirArkaPlandaGuncellendi?.Invoke(this, e);
}
