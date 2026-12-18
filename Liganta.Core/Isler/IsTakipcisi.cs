namespace Liganta.Core.Isler;

public sealed class IsTakipcisi : IAsyncDisposable
{
    private readonly object _kilit = new();
    private readonly CancellationTokenSource _iptal;
    private readonly IsTakipcisi? _ust;
    private readonly HashSet<string> _tekilIsler = new(StringComparer.Ordinal);
    private readonly List<Func<Task>> _kapanisIsleri = [];
    private readonly List<IsTakipcisi> _altlar = [];
    private readonly TaskCompletionSource _bosaldi = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TaskCompletionSource? _kapanis;
    private int _calisan;

    public IsTakipcisi()
        : this(null)
    {
    }

    private IsTakipcisi(IsTakipcisi? ust)
    {
        _ust = ust;
        _iptal = ust is null ? new CancellationTokenSource() : CancellationTokenSource.CreateLinkedTokenSource(ust.Iptal);
        Iptal = _iptal.Token;
    }

    public static event EventHandler<IsHatasiBilgisi>? SahipsizHata;

    public event EventHandler<IsHatasiBilgisi>? HataOlustu;

    public CancellationToken Iptal { get; }

    public bool Kapaniyor
    {
        get
        {
            lock (_kilit)
            {
                return _kapanis is not null;
            }
        }
    }

    public int CalisanIsSayisi
    {
        get
        {
            lock (_kilit)
            {
                return _calisan;
            }
        }
    }

    public bool CalisiyorMu(string tekilAnahtar)
    {
        ArgumentNullException.ThrowIfNull(tekilAnahtar);
        lock (_kilit)
        {
            return _tekilIsler.Contains(tekilAnahtar);
        }
    }

    public Task Baslat(Func<CancellationToken, Task> isTanimi, string? tekilAnahtar = null)
    {
        ArgumentNullException.ThrowIfNull(isTanimi);
        lock (_kilit)
        {
            if (_kapanis is not null)
            {
                return Task.CompletedTask;
            }
            if (tekilAnahtar is not null && !_tekilIsler.Add(tekilAnahtar))
            {
                return Task.CompletedTask;
            }
            _calisan++;
        }
        return CalistirAsync(isTanimi, tekilAnahtar);
    }

    public void KapanisIsiEkle(Func<Task> kapanisIsi)
    {
        ArgumentNullException.ThrowIfNull(kapanisIsi);
        lock (_kilit)
        {
            if (_kapanis is not null)
            {
                throw new InvalidOperationException("Kapanmakta olan takipçiye kapanış işi eklenemez.");
            }
            _kapanisIsleri.Add(kapanisIsi);
        }
    }

    public IsTakipcisi AltTakipciOlustur()
    {
        lock (_kilit)
        {
            var alt = new IsTakipcisi(this);
            if (_kapanis is not null)
            {
                alt._iptal.Cancel();
                alt._kapanis = new TaskCompletionSource();
                alt._kapanis.SetResult();
                return alt;
            }
            _altlar.Add(alt);
            return alt;
        }
    }

    public Task KapatAsync()
    {
        TaskCompletionSource kapanis;
        lock (_kilit)
        {
            if (_kapanis is not null)
            {
                return _kapanis.Task;
            }
            kapanis = _kapanis = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }
        _ = KapatIcAsync(kapanis);
        return kapanis.Task;
    }

    public async ValueTask DisposeAsync()
    {
        await KapatAsync();
        _iptal.Dispose();
    }

    private async Task CalistirAsync(Func<CancellationToken, Task> isTanimi, string? tekilAnahtar)
    {
        try
        {
            await isTanimi(Iptal);
        }
        catch (OperationCanceledException) when (Iptal.IsCancellationRequested)
        {
        }
        catch (Exception hata)
        {
            HataBildir(new IsHatasiBilgisi(hata, Iptal.IsCancellationRequested));
        }
        finally
        {
            lock (_kilit)
            {
                if (tekilAnahtar is not null)
                {
                    _tekilIsler.Remove(tekilAnahtar);
                }
                _calisan--;
                if (_calisan == 0 && _kapanis is not null)
                {
                    _bosaldi.TrySetResult();
                }
            }
        }
    }

    private async Task KapatIcAsync(TaskCompletionSource kapanis)
    {
        try
        {
            IptalEt();
            IsTakipcisi[] altlar;
            lock (_kilit)
            {
                altlar = [.. _altlar];
            }
            await Task.WhenAll(altlar.Select(alt => alt.KapatAsync()));
            Task bekle;
            lock (_kilit)
            {
                bekle = _calisan == 0 ? Task.CompletedTask : _bosaldi.Task;
            }
            await bekle;
            List<Func<Task>> kapanisIsleri;
            lock (_kilit)
            {
                kapanisIsleri = [.. _kapanisIsleri];
                _kapanisIsleri.Clear();
            }
            foreach (var kapanisIsi in kapanisIsleri)
            {
                try
                {
                    await kapanisIsi();
                }
                catch (Exception hata)
                {
                    HataBildir(new IsHatasiBilgisi(hata, true));
                }
            }
            _ust?.AltCikar(this);
        }
        catch (Exception hata)
        {
            HataBildir(new IsHatasiBilgisi(hata, true));
        }
        finally
        {
            kapanis.TrySetResult();
        }
    }

    private void IptalEt()
    {
        try
        {
            _iptal.Cancel();
        }
        catch (AggregateException hata)
        {
            HataBildir(new IsHatasiBilgisi(hata, true));
        }
    }

    private void AltCikar(IsTakipcisi alt)
    {
        lock (_kilit)
        {
            _altlar.Remove(alt);
        }
    }

    private void HataBildir(IsHatasiBilgisi bilgi)
    {
        var dinleyici = HataOlustu;
        if (dinleyici is not null)
        {
            dinleyici(this, bilgi);
            return;
        }
        if (_ust is not null)
        {
            _ust.HataBildir(bilgi);
            return;
        }
        SahipsizHata?.Invoke(this, bilgi);
    }
}
