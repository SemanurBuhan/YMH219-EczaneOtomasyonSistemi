using System.Net;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Liganta.Core.Asistan;

public sealed class YedekliSohbetIstemcisi : IChatClient
{
    private volatile IChatClient? _ana;
    private volatile IChatClient? _yedek;
    private readonly AsistanModelAyarlari _ayarlar;
    private readonly TimeProvider _saat;
    private readonly Queue<DateTimeOffset> _sonDakika = new();
    private readonly Lock _kilit = new();
    private DateOnly _sayilanGun;
    private int _gunlukIstek;
    private DateTimeOffset _anaBeklemeSonu = DateTimeOffset.MinValue;

    public YedekliSohbetIstemcisi(IChatClient? ana, IChatClient? yedek, AsistanModelAyarlari ayarlar, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        ArgumentNullException.ThrowIfNull(saat);
        _ana = ana;
        _yedek = yedek;
        _ayarlar = ayarlar;
        _saat = saat;
    }

    public void IstemcileriDegistir(IChatClient? ana, IChatClient? yedek)
    {
        lock (_kilit)
        {
            _ana = ana;
            _yedek = yedek;
            _anaBeklemeSonu = DateTimeOffset.MinValue;
            SonAnaHatasi = null;
        }
    }

    public bool AnaVarMi => _ana is not null;

    public bool YedekVarMi => _yedek is not null;

    public YanitKaynagi SonKaynak { get; private set; } = YanitKaynagi.AnaModel;

    public string? SonAnaHatasi { get; private set; }

    public bool AnaKullanilabilirMi()
    {
        if (_ana is null)
        {
            return false;
        }
        lock (_kilit)
        {
            var simdi = _saat.GetUtcNow();
            Temizle(simdi);
            return simdi >= _anaBeklemeSonu
                && _sonDakika.Count < _ayarlar.DakikalikSinir
                && _gunlukIstek < _ayarlar.GunlukSinir;
        }
    }

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(messages);
        var mesajlar = messages as IList<ChatMessage> ?? messages.ToList();
        var ana = _ana;
        var yedek = _yedek;
        if (ana is not null && AnaKullanilabilirMi())
        {
            Say();
            try
            {
                var yanit = await Dene(ana, mesajlar, options, _ayarlar.AnaZamanAsimi, cancellationToken);
                SonKaynak = YanitKaynagi.AnaModel;
                SonAnaHatasi = null;
                return yanit;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                Beklet(_ayarlar.HataBeklemesi, "Ana model zamanında yanıt vermedi.");
            }
            catch (Exception hata) when (hata is not OperationCanceledException)
            {
                Beklet(SinirHatasiMi(hata) ? _ayarlar.SinirBeklemesi : _ayarlar.HataBeklemesi, hata.GetType().Name);
            }
        }
        if (yedek is null)
        {
            throw new AsistanUlasilamadiHatasi(ana is null
                ? "Yapay zekâ anahtarı tanımlı değil."
                : "Ana model yanıt vermedi ve yedek model tanımlı değil.");
        }
        try
        {
            var yanit = await Dene(yedek, mesajlar, options, _ayarlar.YedekZamanAsimi, cancellationToken);
            SonKaynak = YanitKaynagi.YedekModel;
            return yanit;
        }
        catch (OperationCanceledException hata) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AsistanUlasilamadiHatasi("Yedek model zamanında yanıt vermedi.", hata);
        }
        catch (Exception hata) when (hata is not OperationCanceledException)
        {
            throw new AsistanUlasilamadiHatasi("Yedek model yanıt vermedi.", hata);
        }
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var yanit = await GetResponseAsync(messages, options, cancellationToken);
        foreach (var parca in yanit.ToChatResponseUpdates())
        {
            yield return parca;
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose()
    {
        _ana?.Dispose();
        _yedek?.Dispose();
    }

    public static bool SinirHatasiMi(Exception hata)
    {
        for (var ic = hata; ic is not null; ic = ic.InnerException)
        {
            if (ic is HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests }
                || ic.Message.Contains("429", StringComparison.Ordinal)
                || ic.Message.Contains("rate limit", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static async Task<ChatResponse> Dene(IChatClient istemci, IList<ChatMessage> mesajlar, ChatOptions? secenekler, TimeSpan sure, CancellationToken iptal)
    {
        using var zaman = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        zaman.CancelAfter(sure);
        return await istemci.GetResponseAsync(mesajlar, secenekler?.Clone(), zaman.Token);
    }

    private void Say()
    {
        lock (_kilit)
        {
            var simdi = _saat.GetUtcNow();
            Temizle(simdi);
            _sonDakika.Enqueue(simdi);
            _gunlukIstek++;
        }
    }

    private void Beklet(TimeSpan sure, string neden)
    {
        lock (_kilit)
        {
            _anaBeklemeSonu = _saat.GetUtcNow() + sure;
            SonAnaHatasi = neden;
        }
    }

    private void Temizle(DateTimeOffset simdi)
    {
        var gun = DateOnly.FromDateTime(simdi.UtcDateTime);
        if (gun != _sayilanGun)
        {
            _sayilanGun = gun;
            _gunlukIstek = 0;
        }
        while (_sonDakika.Count > 0 && simdi - _sonDakika.Peek() >= TimeSpan.FromMinutes(1))
        {
            _sonDakika.Dequeue();
        }
    }
}
