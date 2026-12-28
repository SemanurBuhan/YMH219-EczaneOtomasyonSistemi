using Liganta.Core.Arayuzler;
using Liganta.Core.Asistan;
using Liganta.Core.Isler;
using Liganta.Core.Kimlik;
using Liganta.Core.Sut.Takip;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Uygulama;

public sealed class SutBildirimSunucusu : IDisposable
{
    private readonly IServiceScopeFactory _kapsamlar;
    private readonly IYetkiDenetleyici _yetki;
    private readonly SutDuyuruHabercisi _haberci;
    private readonly SutOzetDeposu _ozetler;
    private readonly IsTakipcisi _isler;
    private readonly SutTaramaGorevlisi _gorevli;
    private readonly SynchronizationContext _arayuz;
    private readonly TimeProvider _saat;
    private readonly SutBildirimleri _bildirimler = new();
    private bool _basladi;
    private readonly TaskCompletionSource _ilkTarama = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _yenilemeIstendi;
    private bool _tarandi;

    public SutBildirimSunucusu(IServiceScopeFactory kapsamlar, IYetkiDenetleyici yetki, SutDuyuruHabercisi haberci, SutOzetDeposu ozetler, TimeProvider saat, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(kapsamlar);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(haberci);
        ArgumentNullException.ThrowIfNull(ozetler);
        ArgumentNullException.ThrowIfNull(isler);
        _kapsamlar = kapsamlar;
        _yetki = yetki;
        _haberci = haberci;
        _ozetler = ozetler;
        _isler = isler;
        _saat = saat;
        _gorevli = new SutTaramaGorevlisi(yetki, TaraAsync, saat, HataYoneticisi.Gunluge);
        _arayuz = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
    }

    public event EventHandler? Degisti;

    public event EventHandler? SayiDegisti;

    public int Sayi => _bildirimler.Sayi;

    public bool YuklendiMi { get; private set; }

    public IReadOnlyList<SutDuyurusu> Okunmamislar => _bildirimler.Okunmamislar;

    public SutOzeti Ozet(SutDuyurusu duyuru) => _ozetler.Getir(duyuru);

    public void GosterildiIsaretle(IReadOnlyList<SutDuyurusu> duyurular)
    {
        _bildirimler.GosterildiIsaretle(duyurular);
        SayiDegisti?.Invoke(this, EventArgs.Empty);
    }

    public DateTime Simdi => _saat.GetUtcNow().UtcDateTime;

    public void GosterildiIsaretle(DateTime alinmaSiniriUtc)
    {
        _bildirimler.GosterildiIsaretle(alinmaSiniriUtc);
        SayiDegisti?.Invoke(this, EventArgs.Empty);
    }

    public async Task HazirligiBekleAsync(TimeSpan enFazla, CancellationToken iptal)
    {
        using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        sure.CancelAfter(enFazla);
        try
        {
            await _ilkTarama.Task.WaitAsync(sure.Token);
            await _ozetler.HazirlaAsync(Okunmamislar, _isler.Iptal).WaitAsync(sure.Token);
        }
        catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
        {
        }
    }

    public void Baslat()
    {
        if (_basladi || !_yetki.YetkisiVarMi(Yetki.SutTakibi))
        {
            return;
        }
        _basladi = true;
        _haberci.Degisti += HaberGeldi;
        Yenile();
        _isler.Baslat(iptal => Task.Run(() => _gorevli.CalistirAsync(iptal), iptal), "sut-tarama");
    }

    public void Dispose() => _haberci.Degisti -= HaberGeldi;

    private void HaberGeldi(object? gonderen, EventArgs e) => _arayuz.Post(_ => Yenile(), null);

    private void Yenile()
    {
        _yenilemeIstendi = true;
        _isler.Baslat(YenileAsync, "sut-bildirim");
    }

    private async Task YenileAsync(CancellationToken iptal)
    {
        while (_yenilemeIstendi && !iptal.IsCancellationRequested)
        {
            _yenilemeIstendi = false;
            try
            {
                var bekleyenler = await Task.Run(() => BekleyenleriOkuAsync(iptal), iptal);
                _bildirimler.Guncelle(bekleyenler);
                YuklendiMi |= _tarandi;
                _ = _isler.Baslat(hazirlikIptali => OzetleriHazirlaAsync(bekleyenler, hazirlikIptali));
                SayiDegisti?.Invoke(this, EventArgs.Empty);
                Degisti?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception hata) when (!iptal.IsCancellationRequested)
            {
                HataYoneticisi.Gunluge("SUT bildirimleri", hata);
            }
            if (_tarandi && !_yenilemeIstendi)
            {
                _ilkTarama.TrySetResult();
            }
        }
    }

    private async Task OzetleriHazirlaAsync(IReadOnlyList<SutDuyurusu> duyurular, CancellationToken iptal)
    {
        try
        {
            await _ozetler.HazirlaAsync(duyurular, iptal);
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            HataYoneticisi.Gunluge("SUT özetleri", hata);
        }
    }

    private async Task<IReadOnlyList<SutDuyurusu>> BekleyenleriOkuAsync(CancellationToken iptal)
    {
        await using var kapsam = _kapsamlar.CreateAsyncScope();
        var bekleyenler = await kapsam.ServiceProvider.GetRequiredService<ISutTakipRepository>().BekleyenleriGetirAsync(iptal);
        return bekleyenler.Select(b => b.Duyuru).ToList();
    }

    private async Task TaraAsync(CancellationToken iptal)
    {
        try
        {
            await using var kapsam = _kapsamlar.CreateAsyncScope();
            await kapsam.ServiceProvider.GetRequiredService<ISutTakipServisi>().TaraAsync(iptal);
        }
        finally
        {
            _arayuz.Post(_ => TaramaBitti(), null);
        }
    }

    private void TaramaBitti()
    {
        _tarandi = true;
        Yenile();
    }
}
