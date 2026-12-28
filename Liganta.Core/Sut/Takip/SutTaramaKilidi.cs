namespace Liganta.Core.Sut.Takip;

public sealed class SutTaramaKilidi
{
    private readonly SemaphoreSlim _semafor = new(1, 1);

    public Task AlAsync(CancellationToken iptal = default) => _semafor.WaitAsync(iptal);

    public void Birak() => _semafor.Release();
}
