using Liganta.Core.Arayuzler;

namespace Liganta.Core.DisSistemler;

public sealed class ZamanAsimliMedulaServisi : IMedulaServisi
{
    public static TimeSpan VarsayilanZamanAsimi { get; } = TimeSpan.FromSeconds(20);

    private readonly IMedulaServisi _ic;
    private readonly TimeProvider _saat;

    public ZamanAsimliMedulaServisi(IMedulaServisi ic, TimeProvider saat)
        : this(ic, saat, VarsayilanZamanAsimi)
    {
    }

    public ZamanAsimliMedulaServisi(IMedulaServisi ic, TimeProvider saat, TimeSpan zamanAsimi)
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

    public string SistemAdi => _ic.SistemAdi;

    public Task<MedulaSonucu> EReceteSorgulaAsync(string eReceteNo, CancellationToken iptal = default) =>
        CalistirAsync(t => _ic.EReceteSorgulaAsync(eReceteNo, t), iptal);

    public Task<MedulaSonucu> HastaninEReceteleriniSorgulaAsync(string hastaAdSoyad, string? tcKimlikNo, string acikEReceteNo, CancellationToken iptal = default) =>
        CalistirAsync(t => _ic.HastaninEReceteleriniSorgulaAsync(hastaAdSoyad, tcKimlikNo, acikEReceteNo, t), iptal);

    public Task<MedulaSonucu> ReceteKaydetAsync(MedulaReceteIstegi istek, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(istek);
        return CalistirAsync(t => _ic.ReceteKaydetAsync(istek, t), iptal);
    }

    private async Task<MedulaSonucu> CalistirAsync(Func<CancellationToken, Task<MedulaSonucu>> is_, CancellationToken iptal)
    {
        using var sure = new CancellationTokenSource(ZamanAsimi, _saat);
        using var bagli = CancellationTokenSource.CreateLinkedTokenSource(iptal, sure.Token);
        try
        {
            return await is_(bagli.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            return MedulaSonucu.IptalEdildi();
        }
        catch (OperationCanceledException) when (sure.IsCancellationRequested)
        {
            return MedulaSonucu.ZamanAsimi(SistemAdi, ZamanAsimi);
        }
        catch (Exception hata) when (hata is not OperationCanceledException)
        {
            return MedulaSonucu.BaglantiYok(SistemAdi);
        }
    }
}
