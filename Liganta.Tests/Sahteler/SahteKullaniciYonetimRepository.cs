using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;

namespace Liganta.Tests.Sahteler;

public sealed class SahteKullaniciYonetimRepository : IKullaniciYonetimRepository
{
    private readonly SahteKullaniciRepository _kullanicilar;

    public SahteKullaniciYonetimRepository(SahteKullaniciRepository kullanicilar)
    {
        _kullanicilar = kullanicilar;
    }

    public HashSet<Guid> IslemYapanlar { get; } = [];

    public int SilmeSayisi { get; private set; }

    public Task<bool> IslemKaydiVarMiAsync(Guid kullaniciId, CancellationToken iptal = default)
        => Task.FromResult(IslemYapanlar.Contains(kullaniciId));

    public Task SilAsync(Kullanici kullanici, CancellationToken iptal = default)
    {
        SilmeSayisi++;
        _kullanicilar.Kullanicilar.Remove(kullanici);
        return Task.CompletedTask;
    }
}
