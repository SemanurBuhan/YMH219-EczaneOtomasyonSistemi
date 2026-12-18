using Liganta.Core.Kimlik;

namespace Liganta.Core.Arayuzler;

public interface IKullaniciYonetimServisi
{
    Task<IReadOnlyList<KullaniciListeSatiri>> ListeleAsync(bool pasifleriGoster = true, CancellationToken iptal = default);

    Task<KullaniciIslemSonucu> EkleAsync(YeniKullaniciBilgisi bilgi, CancellationToken iptal = default);

    Task<KullaniciSilmeSonucu> SilAsync(Guid kullaniciId, CancellationToken iptal = default);

    Task<KullaniciIslemSonucu> AktiflestirAsync(Guid kullaniciId, CancellationToken iptal = default);

    Task<KullaniciIslemSonucu> ParolaSifirlaAsync(Guid kullaniciId, string yeniParola, string yeniParolaTekrar, CancellationToken iptal = default);
}
