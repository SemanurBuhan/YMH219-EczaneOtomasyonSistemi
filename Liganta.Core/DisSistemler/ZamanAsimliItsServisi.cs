using Liganta.Core.Arayuzler;
using Liganta.Core.Its;

namespace Liganta.Core.DisSistemler;

public sealed class ZamanAsimliItsServisi : IItsServisi
{
    public static TimeSpan VarsayilanZamanAsimi { get; } = TimeSpan.FromSeconds(15);

    private readonly IItsServisi _ic;
    private readonly TimeProvider _saat;
    private readonly TimeSpan _zamanAsimi;

    public ZamanAsimliItsServisi(IItsServisi ic, TimeProvider saat, TimeSpan? zamanAsimi = null)
    {
        ArgumentNullException.ThrowIfNull(ic);
        ArgumentNullException.ThrowIfNull(saat);
        _ic = ic;
        _saat = saat;
        _zamanAsimi = zamanAsimi ?? VarsayilanZamanAsimi;
        if (_zamanAsimi <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(zamanAsimi), zamanAsimi, "Zaman aşımı sıfırdan büyük olmalıdır.");
        }
    }

    public string SistemAdi => _ic.SistemAdi;

    public Task<IReadOnlyList<ItsKutuKaydi>> EczaneKutulariniGetirAsync(CancellationToken iptal = default) =>
        SureyleAsync(_ic.EczaneKutulariniGetirAsync, iptal);

    public Task<ItsBildirimYaniti> BildirAsync(ItsBildirimIstegi istek, CancellationToken iptal = default) =>
        SureyleAsync(t => _ic.BildirAsync(istek, t), iptal);

    private async Task<T> SureyleAsync<T>(Func<CancellationToken, Task<T>> islem, CancellationToken iptal)
    {
        using var sure = new CancellationTokenSource(_zamanAsimi, _saat);
        using var bagli = CancellationTokenSource.CreateLinkedTokenSource(iptal, sure.Token);
        try
        {
            return await islem(bagli.Token);
        }
        catch (OperationCanceledException hata) when (sure.IsCancellationRequested && !iptal.IsCancellationRequested)
        {
            throw new ItsBaglantiHatasi($"{SistemAdi} {_zamanAsimi.TotalSeconds:0} saniyede yanıt vermedi.", hata);
        }
    }
}
