using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;

namespace Liganta.Tests.Sahteler;

public sealed class SahteKullaniciRepository : IKullaniciRepository
{
    public List<Kullanici> Kullanicilar { get; } = [];

    public int KaydetSayisi { get; private set; }

    public Task<Kullanici?> GetirAsync(Guid id, CancellationToken iptal = default)
        => Task.FromResult(Kullanicilar.FirstOrDefault(k => k.Id == id));

    public Task<Kullanici?> KullaniciAdiylaBulAsync(string kullaniciAdi, CancellationToken iptal = default)
        => Task.FromResult(Kullanicilar.FirstOrDefault(k => k.KullaniciAdi == Kullanici.KullaniciAdiNormallestir(kullaniciAdi)));

    public Task<IReadOnlyList<Kullanici>> ListeleAsync(bool sadeceAktifler = false, CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<Kullanici>>(Kullanicilar.Where(k => !sadeceAktifler || k.Aktif).ToList());

    public Task EkleAsync(Kullanici kullanici, CancellationToken iptal = default)
    {
        Kullanicilar.Add(kullanici);
        return Task.CompletedTask;
    }

    public Task GuncelleAsync(Kullanici kullanici, CancellationToken iptal = default) => Task.CompletedTask;

    public Task<int> KaydetAsync(CancellationToken iptal = default)
    {
        KaydetSayisi++;
        return Task.FromResult(0);
    }
}
