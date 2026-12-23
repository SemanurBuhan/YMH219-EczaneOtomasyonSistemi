namespace Liganta.Core.Arayuzler;

public interface IStokServisi
{
    Task<StokGirisSonucu> KarekodlaGirisYapAsync(string hamKarekod, decimal alisFiyati, CancellationToken iptal = default);

    Task<IReadOnlyList<StokDusumu>> StokDusAsync(Guid urunId, int adet, string? aciklama = null, CancellationToken iptal = default);

    Task<IReadOnlyList<MiadiYaklasanParti>> MiadiYaklasanlarAsync(int gun, CancellationToken iptal = default);

    Task<IReadOnlyList<KritikStokBilgisi>> KritikStoktakilerAsync(CancellationToken iptal = default);

    Task<IReadOnlyList<KritikStokBilgisi>> TukenenlerAsync(CancellationToken iptal = default);
}
