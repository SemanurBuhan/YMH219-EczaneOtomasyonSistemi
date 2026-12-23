using Liganta.Core.Its;

namespace Liganta.Core.Arayuzler;

public interface IItsRepository
{
    Task<IReadOnlyList<YerelKutu>> YerelKutulariGetirAsync(CancellationToken iptal = default);

    Task<IReadOnlyDictionary<string, (Guid Id, string Ad)>> GtinUrunleriniGetirAsync(CancellationToken iptal = default);

    Task<IReadOnlySet<Guid>> SiradakiKutulariGetirAsync(CancellationToken iptal = default);

    Task BildirimEkleAsync(ItsBildirimi bildirim, CancellationToken iptal = default);

    Task<ItsBildirimi?> KutununBekleyenBildiriminiGetirAsync(Guid kutuId, ItsBildirimTuru tur, CancellationToken iptal = default);

    Task<IReadOnlyList<ItsBildirimi>> BekleyenBildirimleriGetirAsync(int enFazla, CancellationToken iptal = default);

    Task KarsilastirmaEkleAsync(ItsKarsilastirmaKaydi kayit, CancellationToken iptal = default);

    Task<ItsKarsilastirmaKaydi?> SonKarsilastirmaAsync(CancellationToken iptal = default);

    Task KaydetAsync(CancellationToken iptal = default);
}
