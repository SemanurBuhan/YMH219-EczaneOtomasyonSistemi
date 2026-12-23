using Liganta.Core.Arayuzler;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Ekranlar.MalKabul;

public sealed class IslemBasinaKapsamliStokServisi : IStokServisi
{
    private readonly IServiceScopeFactory _kapsamUretici;

    public IslemBasinaKapsamliStokServisi(IServiceScopeFactory kapsamUretici)
    {
        ArgumentNullException.ThrowIfNull(kapsamUretici);
        _kapsamUretici = kapsamUretici;
    }

    public Task<StokGirisSonucu> KarekodlaGirisYapAsync(string hamKarekod, decimal alisFiyati, CancellationToken iptal = default) =>
        KapsamdaCalistirAsync(servis => servis.KarekodlaGirisYapAsync(hamKarekod, alisFiyati, iptal));

    public Task<IReadOnlyList<StokDusumu>> StokDusAsync(Guid urunId, int adet, string? aciklama = null, CancellationToken iptal = default) =>
        KapsamdaCalistirAsync(servis => servis.StokDusAsync(urunId, adet, aciklama, iptal));

    public Task<IReadOnlyList<MiadiYaklasanParti>> MiadiYaklasanlarAsync(int gun, CancellationToken iptal = default) =>
        KapsamdaCalistirAsync(servis => servis.MiadiYaklasanlarAsync(gun, iptal));

    public Task<IReadOnlyList<KritikStokBilgisi>> KritikStoktakilerAsync(CancellationToken iptal = default) =>
        KapsamdaCalistirAsync(servis => servis.KritikStoktakilerAsync(iptal));

    public Task<IReadOnlyList<KritikStokBilgisi>> TukenenlerAsync(CancellationToken iptal = default) =>
        KapsamdaCalistirAsync(servis => servis.TukenenlerAsync(iptal));

    private async Task<T> KapsamdaCalistirAsync<T>(Func<IStokServisi, Task<T>> islem)
    {
        await using var kapsam = _kapsamUretici.CreateAsyncScope();
        return await islem(kapsam.ServiceProvider.GetRequiredService<IStokServisi>()).ConfigureAwait(false);
    }
}
