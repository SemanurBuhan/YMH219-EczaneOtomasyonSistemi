using Liganta.Core.Arayuzler;
using Liganta.Core.Satislar;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Uygulama;

public sealed class AskidakiKutuTemizleyici : IDisposable
{
    public static readonly TimeSpan VarsayilanAralik = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _kapsamlar;
    private readonly TimeProvider _saat;
    private readonly TimeSpan _aralik;
    private readonly Action<string, Exception> _gunluk;
    private readonly CancellationTokenSource _durdur = new();
    private Task? _dongu;

    public AskidakiKutuTemizleyici(IServiceScopeFactory kapsamlar, TimeProvider saat, Action<string, Exception> gunluk, TimeSpan? aralik = null)
    {
        ArgumentNullException.ThrowIfNull(kapsamlar);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(gunluk);
        _kapsamlar = kapsamlar;
        _saat = saat;
        _gunluk = gunluk;
        _aralik = aralik ?? VarsayilanAralik;
        if (_aralik <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(aralik), _aralik, "Aralık sıfırdan büyük olmalıdır.");
        }
    }

    public async Task<AskidakiKutuSonucu?> BirKezCalistirAsync(CancellationToken iptal = default)
    {
        try
        {
            await using var kapsam = _kapsamlar.CreateAsyncScope();
            return await kapsam.ServiceProvider.GetRequiredService<IYarimSatisServisi>().AskidakiKutulariBirakAsync(iptal);
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception hata)
        {
            _gunluk("Askıdaki kutu temizliği", hata);
            return null;
        }
    }

    public void Baslat()
    {
        if (_dongu is not null)
        {
            return;
        }
        _dongu = Task.Run(DonguAsync);
    }

    public void Dispose()
    {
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

    private async Task DonguAsync()
    {
        using var zamanlayici = new PeriodicTimer(_aralik, _saat);
        try
        {
            while (await zamanlayici.WaitForNextTickAsync(_durdur.Token))
            {
                await BirKezCalistirAsync(_durdur.Token);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
