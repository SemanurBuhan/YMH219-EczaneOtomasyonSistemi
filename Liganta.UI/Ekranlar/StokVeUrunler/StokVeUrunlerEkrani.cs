using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.StokVeUrunler;

public partial class StokVeUrunlerEkrani : UserControl, IStokVeUrunlerGorunumu
{
    private readonly TemaYoneticisi? _tema;
    private readonly CancellationTokenSource _iptal = new();
    private StokVeUrunlerSunucusu? _sunucu;

    public StokVeUrunlerEkrani()
        : this(null)
    {
    }

    public StokVeUrunlerEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
        }
    }

    public void SunucuBagla(StokVeUrunlerSunucusu sunucu)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        _sunucu = sunucu;
    }

    public void YukleniyorGoster(bool yukleniyor)
    {
        if (IsDisposed)
        {
            return;
        }
        if (yukleniyor)
        {
            urunGorunumu.ShowLoadingPanel();
        }
        else
        {
            urunGorunumu.HideLoadingPanel();
        }
    }

    public void SatirlariGoster(IReadOnlyList<UrunSatiri> satirlar)
    {
        if (IsDisposed)
        {
            return;
        }
        urunTablosu.DataSource = satirlar;
        ozetEtiketi.Text = $"{satirlar.Count} ürün";
    }

    public void HataGoster(string mesaj)
    {
        if (IsDisposed)
        {
            return;
        }
        ozetEtiketi.Text = mesaj;
        ozetEtiketi.Appearance.ForeColor = _tema?.DurumRenginiGetir(DurumRengi.Risk).Yazi ?? Color.Firebrick;
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (_sunucu is not null && !DesignMode)
        {
            await _sunucu.YukleAsync(_iptal.Token);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _iptal.Cancel();
            if (_tema is not null)
            {
                _tema.TemaDegisti -= TemaDegisti;
            }
            _iptal.Dispose();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => urunGorunumu.RefreshData();

    private void SatirHucresiBoyaniyor(object? gonderen, RowCellStyleEventArgs e)
    {
        if (_tema is null || e.Column != sutunDurum || urunGorunumu.GetRow(e.RowHandle) is not UrunSatiri satir)
        {
            return;
        }
        var renk = satir.Durum switch
        {
            StokDurumu.Tukendi => DurumRengi.Risk,
            StokDurumu.KritikAltinda => DurumRengi.Uyari,
            _ => DurumRengi.Uygun
        };
        var cift = _tema.DurumRenginiGetir(renk);
        e.Appearance.BackColor = cift.Zemin;
        e.Appearance.ForeColor = cift.Yazi;
        e.Appearance.Options.UseBackColor = true;
        e.Appearance.Options.UseForeColor = true;
    }
}
