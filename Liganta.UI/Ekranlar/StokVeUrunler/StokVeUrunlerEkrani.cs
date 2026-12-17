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

    public void SatirlariGoster(IReadOnlyList<UrunSatiri> satirlar, int toplamUrunSayisi)
    {
        if (IsDisposed)
        {
            return;
        }
        urunTablosu.DataSource = satirlar;
        ozetEtiketi.Appearance.ForeColor = Color.Empty;
        ozetEtiketi.Text = satirlar.Count == toplamUrunSayisi
            ? $"{toplamUrunSayisi} ürün"
            : $"{toplamUrunSayisi} üründen {satirlar.Count} tanesi gösteriliyor";
        _ = SeciliUrunuBildirAsync();
    }

    public void PartileriGoster(string urunAdi, IReadOnlyList<PartiSatiri> partiler)
    {
        if (IsDisposed)
        {
            return;
        }
        partiBasligi.Text = partiler.Count == 0
            ? $"{urunAdi}: stokta parti yok"
            : $"{urunAdi}: {partiler.Count} parti";
        partiTablosu.DataSource = partiler;
    }

    public void PartiPaneliniTemizle()
    {
        if (IsDisposed)
        {
            return;
        }
        partiBasligi.Text = "Partilerini görmek için listeden bir ürün seçin";
        partiTablosu.DataSource = null;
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

    protected override bool ProcessCmdKey(ref Message mesaj, Keys tus)
    {
        if (tus == Keys.F2)
        {
            aramaKutusu.Focus();
            aramaKutusu.SelectAll();
            return true;
        }
        return base.ProcessCmdKey(ref mesaj, tus);
    }

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        urunGorunumu.RefreshData();
        partiGorunumu.RefreshData();
    }

    private void AramaDegisti(object? gonderen, EventArgs e) => _sunucu?.AramaDegistir(aramaKutusu.Text);

    private void TurDegisti(object? gonderen, EventArgs e)
    {
        var tur = turSecimi.SelectedIndex switch
        {
            1 => TurFiltresi.Ilac,
            2 => TurFiltresi.IlacDisi,
            _ => TurFiltresi.Tumu
        };
        _sunucu?.TurDegistir(tur);
    }

    private void KritikFiltresiDegisti(object? gonderen, EventArgs e) => _sunucu?.KritikFiltresiniDegistir(kritikKutusu.Checked);

    private void MiadiYaklasanFiltresiDegisti(object? gonderen, EventArgs e) => _sunucu?.MiadiYaklasanFiltresiniDegistir(miatKutusu.Checked);

    private async void SeciliSatirDegisti(object? gonderen, FocusedRowChangedEventArgs e) => await SeciliUrunuBildirAsync();

    private async Task SeciliUrunuBildirAsync()
    {
        if (_sunucu is null || IsDisposed)
        {
            return;
        }
        var satir = urunGorunumu.GetRow(urunGorunumu.FocusedRowHandle) as UrunSatiri;
        await _sunucu.UrunSecildiAsync(satir, _iptal.Token);
    }

    private void PartiHucresiBoyaniyor(object? gonderen, RowCellStyleEventArgs e)
    {
        if (_tema is null || e.Column != sutunMiatDurumu || partiGorunumu.GetRow(e.RowHandle) is not PartiSatiri parti)
        {
            return;
        }
        var renk = parti.Durum switch
        {
            MiatDurumu.Gecti => DurumRengi.Risk,
            MiatDurumu.Yaklasiyor => DurumRengi.Uyari,
            _ => DurumRengi.Uygun
        };
        var cift = _tema.DurumRenginiGetir(renk);
        e.Appearance.BackColor = cift.Zemin;
        e.Appearance.ForeColor = cift.Yazi;
        e.Appearance.Options.UseBackColor = true;
        e.Appearance.Options.UseForeColor = true;
    }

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
