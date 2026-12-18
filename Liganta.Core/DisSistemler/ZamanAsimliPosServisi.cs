using Liganta.Core.Arayuzler;

namespace Liganta.Core.DisSistemler;

public sealed class ZamanAsimliPosServisi : IPosServisi
{
    public static TimeSpan VarsayilanZamanAsimi { get; } = TimeSpan.FromSeconds(30);

    private readonly IPosServisi _ic;
    private readonly TimeProvider _saat;

    public ZamanAsimliPosServisi(IPosServisi ic, TimeProvider saat)
        : this(ic, saat, VarsayilanZamanAsimi)
    {
    }

    public ZamanAsimliPosServisi(IPosServisi ic, TimeProvider saat, TimeSpan zamanAsimi)
    {
        ArgumentNullException.ThrowIfNull(ic);
        ArgumentNullException.ThrowIfNull(saat);
        if (zamanAsimi <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(zamanAsimi), zamanAsimi, "Zaman aşımı sıfırdan büyük olmalıdır.");
        }
        _ic = ic;
        _saat = saat;
        ZamanAsimi = zamanAsimi;
    }

    public TimeSpan ZamanAsimi { get; }

    public string CihazAdi => _ic.CihazAdi;

    public async Task<PosSonucu> OdemeCekAsync(PosIstegi istek, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(istek);
        using var sure = new CancellationTokenSource(ZamanAsimi, _saat);
        using var bagli = CancellationTokenSource.CreateLinkedTokenSource(iptal, sure.Token);
        try
        {
            return await _ic.OdemeCekAsync(istek, bagli.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            return PosSonucu.IptalEdildi();
        }
        catch (OperationCanceledException) when (sure.IsCancellationRequested)
        {
            return PosSonucu.ZamanAsimi(CihazAdi, ZamanAsimi);
        }
        catch (Exception hata) when (hata is not OperationCanceledException)
        {
            return PosSonucu.CihazHatasi(CihazAdi);
        }
    }
}
