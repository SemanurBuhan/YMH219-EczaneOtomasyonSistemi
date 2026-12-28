using Liganta.Core.Arayuzler;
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
    private readonly IsTakipcisi _isler;
    private readonly SutTaramaGorevlisi _gorevli;
    private readonly SynchronizationContext _arayuz;
    private readonly SutBildirimleri _bildirimler = new();
    private bool _basladi;
    private bool _yenilemeIstendi;

    public SutBildirimSunucusu(IServiceScopeFactory kapsamlar, IYetkiDenetleyici yetki, SutDuyuruHabercisi haberci, TimeProvider saat, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(kapsamlar);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(haberci);
        ArgumentNullException.ThrowIfNull(isler);
        _kapsamlar = kapsamlar;
        _yetki = yetki;
        _haberci = haberci;
        _isler = isler;
        _gorevli = new SutTaramaGorevlisi(yetki, TaraAsync, saat, HataYoneticisi.Gunluge);
        _arayuz = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
    }

    public event EventHandler? Degisti;

    public int Sayi => _bildirimler.Sayi;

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
                _bildirimler.Guncelle(await Task.Run(() => BekleyenleriOkuAsync(iptal), iptal));
                Degisti?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception hata) when (!iptal.IsCancellationRequested)
            {
                HataYoneticisi.Gunluge("SUT bildirimleri", hata);
            }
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
        await using var kapsam = _kapsamlar.CreateAsyncScope();
        await kapsam.ServiceProvider.GetRequiredService<ISutTakipServisi>().TaraAsync(iptal);
    }
}
