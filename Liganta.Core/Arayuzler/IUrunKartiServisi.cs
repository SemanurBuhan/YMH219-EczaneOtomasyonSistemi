using Liganta.Core.Dogrulama;
using Liganta.Core.UrunKarti;

namespace Liganta.Core.Arayuzler;

public interface IUrunKartiServisi
{
    Task<UrunKartiBilgisi?> KartiGetirAsync(Guid urunId, CancellationToken iptal = default);

    Task<DogrulamaSonucu> DogrulaAsync(UrunKartiBilgisi bilgi, Guid? urunId = null, CancellationToken iptal = default);

    Task<UrunKartiKayitSonucu> YeniUrunEkleAsync(UrunKartiBilgisi bilgi, CancellationToken iptal = default);

    Task<UrunKartiKayitSonucu> GuncelleAsync(Guid urunId, UrunKartiBilgisi bilgi, CancellationToken iptal = default);
}
