namespace Liganta.Core.Isler;

public sealed class IsKapsami : IAsyncDisposable
{
    private readonly IAsyncDisposable _kapsam;
    private Task? _kapanis;

    public IsKapsami(IAsyncDisposable kapsam, IServiceProvider hizmetler, IsTakipcisi isler)
    {
        _kapsam = kapsam ?? throw new ArgumentNullException(nameof(kapsam));
        Hizmetler = hizmetler ?? throw new ArgumentNullException(nameof(hizmetler));
        Isler = isler ?? throw new ArgumentNullException(nameof(isler));
    }

    public IServiceProvider Hizmetler { get; }

    public IsTakipcisi Isler { get; }

    public Task KapatAsync() => _kapanis ??= KapatIcAsync();

    public async ValueTask DisposeAsync() => await KapatAsync();

    private async Task KapatIcAsync()
    {
        await Isler.KapatAsync();
        await _kapsam.DisposeAsync();
    }
}
