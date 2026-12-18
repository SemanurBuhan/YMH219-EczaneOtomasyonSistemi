using Liganta.Core.Arayuzler;

namespace Liganta.Core.Isler;

public static class SiraliIslemUzantilari
{
    public static Task<T> SiraylaAsync<T>(this ISiraliIslem sira, string anahtar, Func<CancellationToken, Task<T>> islem, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(sira);
        return sira.SiraylaAsync([anahtar], islem, iptal);
    }
}
