using Liganta.Core.Arayuzler;
using Liganta.Core.Sms;

namespace Liganta.Tests.Sahteler;

public sealed class SahteSmsMesajRepository : ISmsMesajRepository
{
    public List<SmsMesaji> Mesajlar { get; } = [];

    public Task EkleAsync(SmsMesaji mesaj, CancellationToken iptal = default)
    {
        Mesajlar.Add(mesaj);
        return Task.CompletedTask;
    }

    public Task GuncelleAsync(SmsMesaji mesaj, CancellationToken iptal = default) => Task.CompletedTask;

    public Task<IReadOnlyList<SmsMesaji>> SonMesajlariGetirAsync(int enFazla, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<SmsMesaji>>(Mesajlar.OrderByDescending(m => m.OlusturmaZamani).Take(enFazla).ToList());

    public Task<int> KaydetAsync(CancellationToken iptal = default) => Task.FromResult(0);
}
