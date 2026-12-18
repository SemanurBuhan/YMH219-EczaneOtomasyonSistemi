using Liganta.Core.Arayuzler;

namespace Liganta.Core.Isler;

public sealed class DogrudanSiraliIslem : ISiraliIslem
{
    public static DogrudanSiraliIslem Ornek { get; } = new();

    private DogrudanSiraliIslem()
    {
    }

    public Task<T> SiraylaAsync<T>(IReadOnlyCollection<string> anahtarlar, Func<CancellationToken, Task<T>> islem, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(anahtarlar);
        ArgumentNullException.ThrowIfNull(islem);
        return islem(iptal);
    }

    public Task<T> OturumsuzSiraylaAsync<T>(IReadOnlyCollection<string> anahtarlar, Func<CancellationToken, Task<T>> islem, CancellationToken iptal = default) =>
        SiraylaAsync(anahtarlar, islem, iptal);
}
