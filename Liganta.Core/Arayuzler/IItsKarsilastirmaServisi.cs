using Liganta.Core.Its;

namespace Liganta.Core.Arayuzler;

public interface IItsKarsilastirmaServisi
{
    Task<ItsKarsilastirmaSonucu> KarsilastirAsync(CancellationToken iptal = default);

    Task<ItsKarsilastirmaKaydi?> GunlukKarsilastirmaAsync(CancellationToken iptal = default);

    Task<ItsKarsilastirmaKaydi?> SonKarsilastirmaAsync(CancellationToken iptal = default);

    Task<ItsIslemSonucu> FarkiGiderAsync(ItsFarki fark, CancellationToken iptal = default);
}
