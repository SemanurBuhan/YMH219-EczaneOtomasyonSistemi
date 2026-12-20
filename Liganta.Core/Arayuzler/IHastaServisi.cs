using Liganta.Core.Hastalar;

namespace Liganta.Core.Arayuzler;

public interface IHastaServisi
{
    Task<Hasta> EkleAsync(HastaGirdisi girdi, CancellationToken iptal = default);

    Task<Hasta> GuncelleAsync(Guid hastaId, HastaGirdisi girdi, CancellationToken iptal = default);

    Task<Hasta> GetirAsync(Guid hastaId, CancellationToken iptal = default);

    Task<IReadOnlyList<Hasta>> ListeGetirAsync(string? arama, int enFazla = 200, CancellationToken iptal = default);

    Task<int> KayitSayisiAsync(CancellationToken iptal = default);

    Task PasiflestirAsync(Guid hastaId, CancellationToken iptal = default);

    Task AktiflestirAsync(Guid hastaId, CancellationToken iptal = default);

    Task<Hasta> SmsIzniAyarlaAsync(Guid hastaId, bool izin, string? rizaSekli = null, CancellationToken iptal = default);
}
