using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.UI.Ekranlar.UrunKarti;
using Liganta.UI.Menu;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.StokVeUrunler;

public partial class StokVeUrunlerEkrani : UserControl, IStokVeUrunlerGorunumu, IEkranKisayollari
{
    private readonly TemaYoneticisi? _tema;
    private readonly CancellationTokenSource _iptal = new();
    private StokVeUrunlerSunucusu? _sunucu;
    private IUrunKartiPenceresi? _urunKartiPenceresi;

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
            AnaDugmeBicimi.Uygula(yeniUrunDugmesi, _tema.Etkin);
        }
    }

    public void SunucuBagla(StokVeUrunlerSunucusu sunucu)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        _sunucu = sunucu;
    }

    public void UrunKartiPenceresiBagla(IUrunKartiPenceresi pencere)
    {
        ArgumentNullException.ThrowIfNull(pencere);
        _urunKartiPenceresi = pencere;
    }

    public Guid? UrunKartiAc(Guid? urunId) => _urunKartiPenceresi?.Goster(FindForm(), urunId);

    public void UrunuSec(Guid urunId)
    {
        if (IsDisposed)
        {
            return;
        }
        for (var i = 0; i < urunGorunumu.DataRowCount; i++)
        {
            if (urunGorunumu.GetRow(i) is UrunSatiri satir && satir.Id == urunId)
            {
                urunGorunumu.FocusedRowHandle = i;
                urunGorunumu.MakeRowVisible(i);
                urunTablosu.Focus();
                return;
            }
        }
    }

    public void UrunKartiDugmeleriniAyarla(bool yetkiVar, string yetkiYokMesaji)
    {
        if (IsDisposed)
        {
            return;
        }
        yeniUrunDugmesi.Enabled = yetkiVar;
        urunKartiDugmesi.Enabled = yetkiVar;
        var ipucu = yetkiVar ? string.Empty : yetkiYokMesaji;
        yeniUrunDugmesi.ToolTip = ipucu;
        urunKartiDugmesi.ToolTip = ipucu;
    }

    public void BilgiGoster(string mesaj)
    {
        if (IsDisposed)
        {
            return;
        }
        ozetEtiketi.Text = mesaj;
        ozetEtiketi.Appearance.ForeColor = _tema?.DurumRenginiGetir(DurumRengi.Uygun).Yazi ?? Color.Empty;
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

    public bool KisayolIsle(Keys tus)
    {
        if (tus == Keys.F3 && yeniUrunDugmesi.Enabled)
        {
            YeniUrunDugmesiTiklandi(this, EventArgs.Empty);
            return true;
        }
        if (tus == Keys.F2)
        {
            aramaKutusu.Focus();
            aramaKutusu.SelectAll();
            return true;
        }
        return false;
    }

    protected override bool ProcessCmdKey(ref Message mesaj, Keys tus) =>
        KisayolIsle(tus) || base.ProcessCmdKey(ref mesaj, tus);

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        urunGorunumu.RefreshData();
        partiGorunumu.RefreshData();
        if (_tema is not null)
        {
            AnaDugmeBicimi.Uygula(yeniUrunDugmesi, _tema.Etkin);
        }
    }

    private async void YeniUrunDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is not null)
        {
            await _sunucu.YeniUrunIstendiAsync(_iptal.Token);
        }
    }

    private async void UrunKartiDugmesiTiklandi(object? gonderen, EventArgs e) => await UrunKartiniAcAsync();

    private async Task UrunKartiniAcAsync()
    {
        if (_sunucu is not null)
        {
            await _sunucu.UrunKartiIstendiAsync(urunGorunumu.GetRow(urunGorunumu.FocusedRowHandle) as UrunSatiri, _iptal.Token);
        }
    }

    private async void SatirCiftTiklandi(object? gonderen, EventArgs e)
    {
        var vurus = urunGorunumu.CalcHitInfo(urunTablosu.PointToClient(MousePosition));
        if (vurus.InRow)
        {
            await UrunKartiniAcAsync();
        }
    }

    private async void SatirTusuBasildi(object? gonderen, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            await UrunKartiniAcAsync();
        }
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
