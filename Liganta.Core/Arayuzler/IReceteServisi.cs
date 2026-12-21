using Liganta.Core.Receteler;

namespace Liganta.Core.Arayuzler;

public interface IReceteServisi
{
    Task<ReceteSorguSonucu> EReceteSorgulaAsync(string eReceteNo, Guid? hastaId = null, CancellationToken iptal = default);

    Task<Recete> GetirAsync(Guid receteId, CancellationToken iptal = default);

    Task<EslenenKutu> KarekodEsleAsync(Guid receteId, string hamKarekod, CancellationToken iptal = default);

    Task<KatilimPayiHesabi> KatilimPayiHesaplaAsync(Guid receteId, CancellationToken iptal = default);

    Task KutuEslemesiniKaldirAsync(Guid receteId, Guid eslenenKutuId, CancellationToken iptal = default);

    Task<Recete> ElleReceteOlusturAsync(ElleReceteGirdisi girdi, CancellationToken iptal = default);

    Task<ReceteKarsilamaSonucu> KarsilaAsync(Guid receteId, CancellationToken iptal = default);

    Task<IReadOnlyList<string>> HastaninDigerEReceteleriAsync(Guid receteId, CancellationToken iptal = default);

    Task<IReadOnlyList<Recete>> HastaninOdenecekReceteleriAsync(Guid hastaId, CancellationToken iptal = default);

    Task<TopluReceteOdemesi> TekOdemedeToplaAsync(Guid hastaId, IReadOnlyCollection<Guid> receteIdleri, CancellationToken iptal = default);

    Task<string?> DemoKarekodOnerAsync(Guid receteId, CancellationToken iptal = default);

    Task<IReadOnlyList<Recete>> DurumaGoreGetirAsync(ReceteDurumu durum, CancellationToken iptal = default);
}
