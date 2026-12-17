using Liganta.Core.Kimlik;

namespace Liganta.Core.Arayuzler;

public interface IKullaniciRepository
{
    Task<Kullanici?> GetirAsync(Guid id, CancellationToken iptal = default);

    Task<Kullanici?> KullaniciAdiylaBulAsync(string kullaniciAdi, CancellationToken iptal = default);

    Task<IReadOnlyList<Kullanici>> ListeleAsync(bool sadeceAktifler = false, CancellationToken iptal = default);

    Task EkleAsync(Kullanici kullanici, CancellationToken iptal = default);

    Task GuncelleAsync(Kullanici kullanici, CancellationToken iptal = default);

    Task<int> KaydetAsync(CancellationToken iptal = default);
}
