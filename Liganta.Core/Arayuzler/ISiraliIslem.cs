namespace Liganta.Core.Arayuzler;

public interface ISiraliIslem
{
    Task<T> SiraylaAsync<T>(IReadOnlyCollection<string> anahtarlar, Func<CancellationToken, Task<T>> islem, CancellationToken iptal = default);

    Task<T> OturumsuzSiraylaAsync<T>(IReadOnlyCollection<string> anahtarlar, Func<CancellationToken, Task<T>> islem, CancellationToken iptal = default);
}
