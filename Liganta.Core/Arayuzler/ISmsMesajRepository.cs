using Liganta.Core.Sms;

namespace Liganta.Core.Arayuzler;

public interface ISmsMesajRepository
{
    Task EkleAsync(SmsMesaji mesaj, CancellationToken iptal = default);

    Task GuncelleAsync(SmsMesaji mesaj, CancellationToken iptal = default);

    Task<IReadOnlyList<SmsMesaji>> SonMesajlariGetirAsync(int enFazla, CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
