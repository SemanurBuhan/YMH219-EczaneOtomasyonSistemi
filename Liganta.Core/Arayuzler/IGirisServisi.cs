using Liganta.Core.Kimlik;

namespace Liganta.Core.Arayuzler;

public interface IGirisServisi
{
    Task<GirisSonucu> GirisYapAsync(string kullaniciAdi, string parola, CancellationToken iptal = default);

    Task CikisYapAsync(CancellationToken iptal = default);

    Task PasifOturumuKapatAsync(CancellationToken iptal = default);
}
