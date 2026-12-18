using Liganta.Core.Kimlik;

namespace Liganta.Core.Arayuzler;

public interface IKullaniciYonetimRepository
{
    Task<bool> IslemKaydiVarMiAsync(Guid kullaniciId, CancellationToken iptal = default);

    Task SilAsync(Kullanici kullanici, CancellationToken iptal = default);
}
