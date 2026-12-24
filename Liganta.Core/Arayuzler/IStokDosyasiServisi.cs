using Liganta.Core.StokDosyasi;

namespace Liganta.Core.Arayuzler;

public interface IStokDosyasiServisi
{
    Task<StokDosyasiOnizleme> KontrolEtAsync(Stream dosya, string dosyaAdi, CancellationToken iptal = default);

    Task<StokDosyasiSonucu> YukleAsync(StokDosyasiOnizleme onizleme, CancellationToken iptal = default);

    void SablonYaz(Stream hedef, string dosyaAdi);
}
