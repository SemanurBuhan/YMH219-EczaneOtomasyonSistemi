using Liganta.Core.Asistan;
using Liganta.Core.Sut.Takip;

namespace Liganta.Core.Arayuzler;

public interface IAsistanSorgulari
{
    Task<IReadOnlyList<UrunStokSatiri>> UrunStokAraAsync(string aranan, int enFazla, CancellationToken iptal = default);

    Task<IReadOnlyList<UrunStokSatiri>> KritikStokAsync(CancellationToken iptal = default);

    Task<int> TukenenUrunSayisiAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<MiadSatiri>> MiadiYaklasanAsync(DateOnly sonTarih, CancellationToken iptal = default);

    Task<SatisToplami> SatisToplamiAsync(DateTime baslangicUtc, DateTime bitisUtc, CancellationToken iptal = default);

    Task<IReadOnlyList<CokSatanSatiri>> EnCokSatanlarAsync(DateTime baslangicUtc, DateTime bitisUtc, int enFazla, CancellationToken iptal = default);

    Task<ReceteSayilari> ReceteSayilariAsync(DateTime baslangicUtc, DateTime bitisUtc, CancellationToken iptal = default);

    Task<int> GidenKutusundakiReceteSayisiAsync(CancellationToken iptal = default);

    Task<int> HastaSayisiAsync(CancellationToken iptal = default);

    Task<VeresiyeToplami> VeresiyeToplamiAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<SutDuyurusu>> SutDuyurulariAsync(DateTime kararBaslangicUtc, CancellationToken iptal = default);

    Task<IReadOnlyList<string>> HastaAdlariAsync(CancellationToken iptal = default);
}
