using Liganta.Core.Isler;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Uygulama;

public sealed class AltIcerikYoneticisi
{
    private readonly Control _alan;
    private readonly IServiceProvider _hizmetler;
    private readonly IsTakipcisi? _ekranIsleri;
    private Control? _acik;
    private IsTakipcisi? _acikIsleri;
    private Func<IServiceProvider, Control>? _bekleyen;
    private bool _geciyor;

    public AltIcerikYoneticisi(Control alan, IServiceProvider hizmetler)
    {
        _alan = alan ?? throw new ArgumentNullException(nameof(alan));
        _hizmetler = hizmetler ?? throw new ArgumentNullException(nameof(hizmetler));
        _ekranIsleri = hizmetler.GetService<IsTakipcisi>();
    }

    public Control? Acik => _acik;

    public void Goster(Func<IServiceProvider, Control> fabrika)
    {
        ArgumentNullException.ThrowIfNull(fabrika);
        if (_ekranIsleri is null)
        {
            Kapat();
            Olustur(fabrika, _hizmetler);
            return;
        }
        _bekleyen = fabrika;
        if (_geciyor)
        {
            return;
        }
        _geciyor = true;
        _ekranIsleri.Baslat(GecisleriIsleAsync);
    }

    private async Task GecisleriIsleAsync(CancellationToken iptal)
    {
        try
        {
            while (_bekleyen is { } fabrika && !iptal.IsCancellationRequested)
            {
                _bekleyen = null;
                var eskiIsler = _acikIsleri;
                var eski = _acik;
                _acik = null;
                _acikIsleri = null;
                if (eski is not null)
                {
                    _alan.Controls.Remove(eski);
                }
                if (eskiIsler is not null)
                {
                    await eskiIsler.KapatAsync();
                }
                eski?.Dispose();
                if (_bekleyen is not null || iptal.IsCancellationRequested || _alan.IsDisposed)
                {
                    continue;
                }
                var altIsler = _ekranIsleri!.AltTakipciOlustur();
                _acikIsleri = altIsler;
                Olustur(fabrika, new AltHizmetSaglayici(_hizmetler, altIsler));
            }
        }
        finally
        {
            _geciyor = false;
        }
    }

    private void Olustur(Func<IServiceProvider, Control> fabrika, IServiceProvider hizmetler)
    {
        var kontrol = fabrika(hizmetler);
        kontrol.Dock = DockStyle.Fill;
        _acik = kontrol;
        _alan.Controls.Add(kontrol);
    }

    private void Kapat()
    {
        if (_acik is null)
        {
            return;
        }
        _alan.Controls.Remove(_acik);
        _acik.Dispose();
        _acik = null;
    }

    private sealed class AltHizmetSaglayici : IServiceProvider
    {
        private readonly IServiceProvider _ic;
        private readonly IsTakipcisi _isler;

        public AltHizmetSaglayici(IServiceProvider ic, IsTakipcisi isler)
        {
            _ic = ic;
            _isler = isler;
        }

        public object? GetService(Type hizmetTuru) =>
            hizmetTuru == typeof(IsTakipcisi) ? _isler : _ic.GetService(hizmetTuru);
    }
}
