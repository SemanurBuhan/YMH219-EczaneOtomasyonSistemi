using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler;
using Liganta.Core.Its;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Uygulama;

public sealed class ItsGorevlisi : IDisposable
{
    public static readonly TimeSpan VarsayilanAralik = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _kapsamlar;
    private readonly TimeProvider _saat;
    private readonly Action<string, Exception> _gunluk;
    private readonly ISimulatorAyarlari _ayarlar;
    private readonly TimeSpan _aralik;
    private readonly SemaphoreSlim _tekCalisma = new(1, 1);
    private readonly CancellationTokenSource _durdur = new();
    private Task? _dongu;

    public ItsGorevlisi(IServiceScopeFactory kapsamlar, TimeProvider saat, Action<string, Exception> gunluk, ISimulatorAyarlari ayarlar, TimeSpan? aralik = null)
    {
        ArgumentNullException.ThrowIfNull(kapsamlar);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(gunluk);
        ArgumentNullException.ThrowIfNull(ayarlar);
        _kapsamlar = kapsamlar;
        _saat = saat;
        _gunluk = gunluk;
        _ayarlar = ayarlar;
        _aralik = aralik ?? VarsayilanAralik;
        if (_aralik <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(aralik), _aralik, "Aralık sıfırdan büyük olmalıdır.");
        }
    }

    public async Task BirKezCalistirAsync(CancellationToken iptal = default)
    {
        await _tekCalisma.WaitAsync(iptal);
        try
        {
            await using var kapsam = _kapsamlar.CreateAsyncScope();
            var gonderim = await kapsam.ServiceProvider.GetRequiredService<IItsBildirimKuyrugu>().BekleyenleriGonderAsync(iptal);
            if (gonderim.BaglantiHatasi is null)
            {
                await kapsam.ServiceProvider.GetRequiredService<IItsKarsilastirmaServisi>().GunlukKarsilastirmaAsync(iptal);
            }
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
        }
        catch (ItsHatasi)
        {
        }
        catch (Exception hata)
        {
            _gunluk("İTS görevi", hata);
        }
        finally
        {
            _tekCalisma.Release();
        }
    }

    public void Baslat()
    {
        if (_dongu is not null)
        {
            return;
        }
        _ayarlar.DurumDegisti += DurumDegisti;
        _dongu = Task.Run(DonguAsync);
    }

    public void Dispose()
    {
        _ayarlar.DurumDegisti -= DurumDegisti;
        _durdur.Cancel();
        try
        {
            _dongu?.GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
        }
        _durdur.Dispose();
    }

    private void DurumDegisti(object? gonderen, SimulatorDurumuDegistiOlayBilgisi e)
    {
        if (e.Sistem == DisSistemTuru.Its && e.Yeni == SimulatorDurumu.Onay && !_durdur.IsCancellationRequested)
        {
            var iptal = _durdur.Token;
            _ = Task.Run(() => BirKezCalistirAsync(iptal), iptal);
        }
    }

    private async Task DonguAsync()
    {
        using var zamanlayici = new PeriodicTimer(_aralik, _saat);
        try
        {
            do
            {
                await BirKezCalistirAsync(_durdur.Token);
            }
            while (await zamanlayici.WaitForNextTickAsync(_durdur.Token));
        }
        catch (OperationCanceledException)
        {
        }
    }
}
