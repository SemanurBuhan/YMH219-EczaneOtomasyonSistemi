using Liganta.Core.DisSistemler;

namespace Liganta.Core.Arayuzler;

public interface IMedulaServisi
{
    string SistemAdi { get; }

    Task<MedulaSonucu> EReceteSorgulaAsync(string eReceteNo, CancellationToken iptal = default);

    Task<MedulaSonucu> HastaninEReceteleriniSorgulaAsync(string hastaAdSoyad, string? tcKimlikNo, string acikEReceteNo, CancellationToken iptal = default);

    Task<MedulaSonucu> ReceteKaydetAsync(MedulaReceteIstegi istek, CancellationToken iptal = default);
}
