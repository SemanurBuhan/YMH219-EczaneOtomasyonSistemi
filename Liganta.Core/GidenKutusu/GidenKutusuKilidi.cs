namespace Liganta.Core.GidenKutusu;

public sealed class GidenKutusuKilidi
{
    private readonly SemaphoreSlim _semafor = new(1, 1);

    public Task<bool> AlmayiDeneAsync(CancellationToken iptal = default) => _semafor.WaitAsync(0, iptal);

    public void Birak() => _semafor.Release();
}
