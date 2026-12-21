using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler;
using Liganta.Core.GidenKutusu;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Uygulama;

public sealed class GidenKutusuGondericisi : IDisposable
{
    public static readonly TimeSpan VarsayilanAralik = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _kapsamlar;
    private readonly TimeProvider _saat;
    private readonly TimeSpan _aralik;
    private readonly Action<string, Exception> _gunluk;
    private readonly ISimulatorAyarlari? _ayarlar;
    private readonly CancellationTokenSource _durdur = new();
    private Task? _dongu;

    public GidenKutusuGondericisi(IServiceScopeFactory kapsamlar, TimeProvider saat, Action<string, Exception> gunluk, ISimulatorAyarlari? ayarlar = null, TimeSpan? aralik = null)
    {
        ArgumentNullException.ThrowIfNull(kapsamlar);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(gunluk);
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

    public event EventHandler<GidenKutusuGonderimSonucu>? Gonderildi;

    public async Task<GidenKutusuGonderimSonucu?> BirKezCalistirAsync(bool zamaniBeklemeden = false, CancellationToken iptal = default)
    {
        try
        {
            await using var kapsam = _kapsamlar.CreateAsyncScope();
            var sonuc = await kapsam.ServiceProvider.GetRequiredService<IGidenKutusuServisi>().BekleyenleriGonderAsync(zamaniBeklemeden, iptal);
            if (sonuc.Gonderilen > 0 || sonuc.Reddedilen > 0)
            {
                Gonderildi?.Invoke(this, sonuc);
            }
            return sonuc;
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception hata)
        {
            _gunluk("Giden kutusu gönderimi", hata);
            return null;
        }
    }

    public void Baslat()
    {
        if (_dongu is not null)
        {
            return;
        }
        if (_ayarlar is not null)
        {
            _ayarlar.DurumDegisti += SimulatorDurumuDegisti;
        }
        _dongu = Task.Run(DonguAsync);
    }

    public void Dispose()
    {
        if (_ayarlar is not null)
        {
            _ayarlar.DurumDegisti -= SimulatorDurumuDegisti;
        }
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

    private void SimulatorDurumuDegisti(object? gonderen, SimulatorDurumuDegistiOlayBilgisi e)
    {
        if (e.Sistem == DisSistemTuru.Medula && e.Yeni == SimulatorDurumu.Onay && !_durdur.IsCancellationRequested)
        {
            _ = Task.Run(() => BirKezCalistirAsync(true, _durdur.Token));
        }
    }

    private async Task DonguAsync()
    {
        using var zamanlayici = new PeriodicTimer(_aralik, _saat);
        try
        {
            while (await zamanlayici.WaitForNextTickAsync(_durdur.Token))
            {
                await BirKezCalistirAsync(false, _durdur.Token);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
