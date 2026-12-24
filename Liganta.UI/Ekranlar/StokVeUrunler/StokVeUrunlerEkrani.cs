using System.Drawing.Drawing2D;
using DevExpress.Utils;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Isler;
using Liganta.Core.StokDosyasi;
using Liganta.UI.Ekranlar.StokDosyasi;
using Liganta.UI.Ekranlar.UrunKarti;
using DevExpress.XtraLayout.Utils;
using Liganta.UI.Menu;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.StokVeUrunler;

public partial class StokVeUrunlerEkrani : UserControl, IStokVeUrunlerGorunumu, IEkranKisayollari, IAltEkranIsteyen, IEnAzYukseklikBildiren
{
    public const int YanYanaSiniri = 1100;
    public const int CipSatiriSiniri = 1140;
    public const int BaslikEnAzGenisligi = 260;

    private bool _ikiSatirFiltre;
    private bool _yerlesiyor;
    private readonly TemaYoneticisi? _tema;
    private IsTakipcisi? _isler;
    private StokVeUrunlerSunucusu? _sunucu;
    private IUrunKartiPenceresi? _urunKartiPenceresi;
    private IStokDosyasiPenceresi? _dosyaPenceresi;

    private readonly ToolTipController _adIpucu = new();

    public StokVeUrunlerEkrani()
        : this(null)
    {
    }

    public StokVeUrunlerEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        urunTablosu.ToolTipController = _adIpucu;
        _adIpucu.GetActiveObjectInfo += AdIpucuIstendi;
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            RenkleriUygula();
        }
        PartiPaneliniTemizle();
        bilgiEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
    }

    private int Ol(int piksel) => Olcu.Ol(this, piksel);

    public int EnAzYukseklik(int genislik) =>
        genislik >= Ol(YanYanaSiniri) ? 0 : baslikPaneli.Height + filtreDuzeni.Height + (bilgiSeridi.Visible ? bilgiSeridi.Height : 0) + disaAktarma.Height + Ol(300) + Ol(340);

    protected override void OnLayout(LayoutEventArgs e)
    {
        DuzeniAyarla();
        base.OnLayout(e);
    }

    private void DuzeniAyarla()
    {
        if (_yerlesiyor || ClientSize.Width <= 0)
        {
            return;
        }
        _yerlesiyor = true;
        try
        {
            BasligiYerlestir();
            var turGen = turSecimi.Properties.Items.Cast<object>().Max(o => Olcu.Genislik(o.ToString(), Olcu.Yazi(turSecimi))) + Ol(48);
            if (turOgesi.MinSize.Width != turGen)
            {
                turOgesi.SizeConstraintsType = DevExpress.XtraLayout.SizeConstraintsType.Custom;
                turOgesi.MinSize = new Size(turGen, 0);
                turOgesi.MaxSize = new Size(turGen, 0);
            }
            var ikiSatir = ClientSize.Width < Ol(CipSatiriSiniri);
            if (ikiSatir != _ikiSatirFiltre)
            {
                _ikiSatirFiltre = ikiSatir;
                filtreDuzeni.BeginUpdate();
                if (ikiSatir)
                {
                    tumuOgesi.Move(aramaOgesi, InsertType.Bottom);
                    miadOgesi.Move(tumuOgesi, InsertType.Right);
                    kritikOgesi.Move(miadOgesi, InsertType.Right);
                    tukenenOgesi.Move(kritikOgesi, InsertType.Right);
                }
                else
                {
                    tumuOgesi.Move(turOgesi, InsertType.Right);
                    miadOgesi.Move(tumuOgesi, InsertType.Right);
                    kritikOgesi.Move(miadOgesi, InsertType.Right);
                    tukenenOgesi.Move(kritikOgesi, InsertType.Right);
                }
                filtreDuzeni.EndUpdate();
            }
            var filtreYuk = (ikiSatir ? 2 : 1) * Ol(40) + Ol(16) + (ikiSatir ? Ol(4) : 0);
            if (filtreDuzeni.Height != filtreYuk)
            {
                filtreDuzeni.Height = filtreYuk;
            }
            if (bilgiSeridi.Visible)
            {
                var metinGen = Math.Max(Ol(120), ClientSize.Width - bilgiSeridi.Padding.Horizontal - fiyatGozdenGecirDugmesi.Width - bilgiEtiketi.Padding.Horizontal);
                var seritYuk = Math.Max(Olcu.DugmeYuksekligi(fiyatGozdenGecirDugmesi), Olcu.Yukseklik(bilgiEtiketi, metinGen)) + bilgiSeridi.Padding.Vertical;
                if (bilgiSeridi.Height != seritYuk)
                {
                    bilgiSeridi.Height = seritYuk;
                }
            }
            var yanYana = ClientSize.Width >= Ol(YanYanaSiniri);
            if (bolucu.Horizontal != yanYana)
            {
                bolucu.Horizontal = yanYana;
            }
            var hedef = yanYana ? Ol(360) : Ol(340);
            if (bolucu.SplitterPosition != hedef)
            {
                bolucu.SplitterPosition = hedef;
            }
        }
        finally
        {
            _yerlesiyor = false;
        }
    }

    private void BasligiYerlestir()
    {
        var x = 0;
        foreach (var dugme in new[] { dosyaDugmesi, sayimDugmesi, yeniUrunDugmesi }.Where(d => d.Visible || !IsHandleCreated))
        {
            if (dugme.Left != x)
            {
                dugme.Left = x;
            }
            x = dugme.Right + Ol(12);
        }
        var genislik = Math.Max(1, x - Ol(12));
        var altta = baslikPaneli.Width - baslikPaneli.Padding.Horizontal - genislik < Ol(BaslikEnAzGenisligi);
        var yer = altta ? DockStyle.Bottom : DockStyle.Right;
        if (eylemPaneli.Dock != yer)
        {
            eylemPaneli.Dock = yer;
        }
        if (altta)
        {
            eylemPaneli.Height = Ol(56);
        }
        else if (eylemPaneli.Width != genislik)
        {
            eylemPaneli.Width = genislik;
        }
        var yukseklik = Ol(altta ? 88 + 60 : 88);
        if (baslikPaneli.Height != yukseklik)
        {
            baslikPaneli.Height = yukseklik;
        }
    }

    public event EventHandler<AltEkranTuru>? AltEkranIstendi;

    public void SunucuBagla(StokVeUrunlerSunucusu sunucu, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        ArgumentNullException.ThrowIfNull(isler);
        _sunucu = sunucu;
        _isler = isler;
    }

    private void IsBaslat(Func<StokVeUrunlerSunucusu, CancellationToken, Task> isTanimi, string? tekilAnahtar = null)
    {
        if (_sunucu is { } sunucu && _isler is not null && !IsDisposed)
        {
            _isler.Baslat(iptal => isTanimi(sunucu, iptal), tekilAnahtar);
        }
    }

    public void UrunKartiPenceresiBagla(IUrunKartiPenceresi pencere)
    {
        ArgumentNullException.ThrowIfNull(pencere);
        _urunKartiPenceresi = pencere;
    }

    public void DosyaPenceresiBagla(IStokDosyasiPenceresi pencere)
    {
        ArgumentNullException.ThrowIfNull(pencere);
        _dosyaPenceresi = pencere;
    }

    public StokDosyasiSonucu? DosyadanYukle() => _isler is null ? null : _dosyaPenceresi?.Goster(FindForm(), _isler);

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
        yeniUrunDugmesi.Visible = yetkiVar;
        urunKartiDugmesi.Visible = yetkiVar;
        PerformLayout();
    }

    public void AltEkranDugmeleriniAyarla(bool sayimVar, bool fiyatOnayiVar, bool dosyaVar)
    {
        if (IsDisposed)
        {
            return;
        }
        sayimDugmesi.Visible = sayimVar;
        dosyaDugmesi.Visible = dosyaVar;
        bilgiSeridi.Visible = fiyatOnayiVar;
        PerformLayout();
    }

    public void FiltreSec(StokFiltresi filtre)
    {
        var cip = filtre switch
        {
            StokFiltresi.MiadiYaklasan => miadCipi,
            StokFiltresi.Kritik => kritikCipi,
            StokFiltresi.Tukenen => tukenenCipi,
            _ => tumuCipi
        };
        cip.Checked = true;
    }

    public void FiltreSayilariniGoster(int tumu, int miadiYaklasan, int kritik, int tukenen)
    {
        if (IsDisposed)
        {
            return;
        }
        tumuCipi.Text = $"Tümü  {tumu}";
        miadCipi.Text = $"Miadı 60 gün içinde  {miadiYaklasan}";
        kritikCipi.Text = $"Kritik seviyede  {kritik}";
        tukenenCipi.Text = $"Tükenenler  {tukenen}";
    }

    public void UrunBilgisiniGoster(UrunSatiri urun)
    {
        if (IsDisposed)
        {
            return;
        }
        kartAdiEtiketi.Text = urun.Ad;
        kartBarkodEtiketi.Text = $"Barkod {urun.Barkod}";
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

    public void SatirlariGoster(IReadOnlyList<UrunSatiri> satirlar, int toplamUrunSayisi, decimal stokDegeri)
    {
        if (IsDisposed)
        {
            return;
        }
        urunTablosu.DataSource = satirlar;
        KisaSutunlariSabitle();
        ozetEtiketi.Appearance.ForeColor = Color.Empty;
        ozetEtiketi.Text = satirlar.Count == toplamUrunSayisi
            ? $"{toplamUrunSayisi} ürün, stok değeri {Liganta.Core.Urunler.Para.Metin(stokDegeri)}."
            : $"{toplamUrunSayisi} üründen {satirlar.Count} tanesi gösteriliyor.";
        SeciliUrunuBildir();
    }

    private void KisaSutunlariSabitle()
    {
        var yazi = urunGorunumu.PaintAppearance.Row.GetFont() ?? Olcu.Yazi(urunTablosu);
        urunGorunumu.BeginUpdate();
        foreach (var (sutun, ornek) in new[]
        {
            (sutunToplamStok, "9.999"),
            (sutunEnYakinMiad, "Haziran 2028"),
            (sutunSatisFiyati, ParaSutunlari.UzunFiyatOrnegi),
            (sutunDurum, "Miadı yaklaşıyor")
        })
        {
            var genislik = Math.Max(Olcu.Genislik(sutun.GetCaption(), yazi), Olcu.Genislik(ornek, yazi)) + Olcu.Ol(urunTablosu, 24);
            sutun.OptionsColumn.FixedWidth = true;
            sutun.MinWidth = genislik;
            sutun.Width = genislik;
        }
        urunGorunumu.EndUpdate();
    }

    public void PartileriGoster(string urunAdi, IReadOnlyList<PartiSatiri> partiler)
    {
        if (IsDisposed)
        {
            return;
        }
        partiBasligi.Text = partiler.Count == 0 ? "Raftaki kutular: stokta parti yok" : "Raftaki kutular";
        partiTablosu.DataSource = partiler;
    }

    public void PartiPaneliniTemizle()
    {
        if (IsDisposed)
        {
            return;
        }
        partiBasligi.Text = "Raftaki kutular";
        kartAdiEtiketi.Text = "Listeden bir ürün seçin";
        kartBarkodEtiketi.Text = string.Empty;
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

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode)
        {
            IsBaslat((sunucu, iptal) => sunucu.YukleAsync(iptal), "yukle");
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _adIpucu.GetActiveObjectInfo -= AdIpucuIstendi;
            _adIpucu.Dispose();
            if (_tema is not null)
            {
                _tema.TemaDegisti -= TemaDegisti;
            }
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
        RenkleriUygula();
    }

    private void RenkleriUygula()
    {
        if (_tema is null)
        {
            return;
        }
        AnaDugmeBicimi.Uygula(yeniUrunDugmesi, _tema.Etkin);
        var bilgi = _tema.DurumRenginiGetir(DurumRengi.Bilgi);
        bilgiSeridi.Appearance.BackColor = bilgi.Zemin;
        bilgiSeridi.Appearance.Options.UseBackColor = true;
        bilgiEtiketi.Appearance.ForeColor = bilgi.Yazi;
        bilgiEtiketi.Appearance.Options.UseForeColor = true;
        kartBarkodEtiketi.Appearance.ForeColor = _tema.Etkin.IkincilMetin;
        kartBarkodEtiketi.Appearance.Options.UseForeColor = true;
    }

    private void YeniUrunDugmesiTiklandi(object? gonderen, EventArgs e) =>
        IsBaslat((sunucu, iptal) => sunucu.YeniUrunIstendiAsync(iptal), "urun-karti");

    private void UrunKartiDugmesiTiklandi(object? gonderen, EventArgs e) => UrunKartiniAc();

    private void UrunKartiniAc()
    {
        var satir = urunGorunumu.GetRow(urunGorunumu.FocusedRowHandle) as UrunSatiri;
        IsBaslat((sunucu, iptal) => sunucu.UrunKartiIstendiAsync(satir, iptal), "urun-karti");
    }

    private void SatirCiftTiklandi(object? gonderen, EventArgs e)
    {
        var vurus = urunGorunumu.CalcHitInfo(urunTablosu.PointToClient(MousePosition));
        if (vurus.InRow)
        {
            UrunKartiniAc();
        }
    }

    private void SatirTusuBasildi(object? gonderen, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            UrunKartiniAc();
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

    private void FiltreCipiDegisti(object? gonderen, EventArgs e)
    {
        if (gonderen is not DevExpress.XtraEditors.CheckButton cip || !cip.Checked)
        {
            return;
        }
        var filtre = cip == miadCipi ? StokFiltresi.MiadiYaklasan
            : cip == kritikCipi ? StokFiltresi.Kritik
            : cip == tukenenCipi ? StokFiltresi.Tukenen
            : StokFiltresi.Tumu;
        _sunucu?.FiltreDegistir(filtre);
    }

    private void DosyaDugmesiTiklandi(object? gonderen, EventArgs e) =>
        IsBaslat((sunucu, iptal) => sunucu.DosyadanYukleAsync(iptal), "stok-dosyasi");

    private void SayimDugmesiTiklandi(object? gonderen, EventArgs e) => AltEkranIstendi?.Invoke(this, AltEkranTuru.StokSayimi);

    private void FiyatGozdenGecirTiklandi(object? gonderen, EventArgs e) => AltEkranIstendi?.Invoke(this, AltEkranTuru.FiyatOnayi);

    private void SeciliSatirDegisti(object? gonderen, FocusedRowChangedEventArgs e) => SeciliUrunuBildir();

    private void SeciliUrunuBildir()
    {
        if (IsDisposed)
        {
            return;
        }
        var satir = urunGorunumu.GetRow(urunGorunumu.FocusedRowHandle) as UrunSatiri;
        IsBaslat((sunucu, iptal) => sunucu.UrunSecildiAsync(satir, iptal));
    }

    private void PartiHucresiBoyaniyor(object? gonderen, RowCellStyleEventArgs e)
    {
        if (_tema is null || e.Column != sutunMiadDurumu || partiGorunumu.GetRow(e.RowHandle) is not PartiSatiri parti)
        {
            return;
        }
        var renk = parti.Durum switch
        {
            MiadDurumu.Gecti => DurumRengi.Risk,
            MiadDurumu.Yaklasiyor => DurumRengi.Uyari,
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
        if (_tema is null || urunGorunumu.GetRow(e.RowHandle) is not UrunSatiri satir)
        {
            return;
        }
        if (e.Column == sutunToplamStok && satir.Durum is StokDurumu.Tukendi or StokDurumu.KritikAltinda)
        {
            e.Appearance.ForeColor = _tema.DurumRenginiGetir(DurumRengi.Risk).Yazi;
            e.Appearance.FontStyleDelta = FontStyle.Bold;
        }
        else if (e.Column == sutunEnYakinMiad && satir.MiadiYaklasiyor)
        {
            e.Appearance.ForeColor = _tema.DurumRenginiGetir(DurumRengi.Uyari).Yazi;
            e.Appearance.FontStyleDelta = FontStyle.Bold;
        }
    }

    private void AdIpucuIstendi(object? gonderen, ToolTipControllerGetActiveObjectInfoEventArgs e)
    {
        if (e.SelectedControl != urunTablosu)
        {
            return;
        }
        var isabet = urunGorunumu.CalcHitInfo(e.ControlMousePosition);
        if (!isabet.InRowCell || isabet.Column != sutunAd || urunGorunumu.GetRow(isabet.RowHandle) is not UrunSatiri satir)
        {
            return;
        }
        using var kalin = new Font(urunGorunumu.Appearance.Row.GetFont(), FontStyle.Bold);
        if (Olcu.Genislik(satir.Ad, kalin) > sutunAd.VisibleWidth - 16)
        {
            e.Info = new ToolTipControlInfo(isabet.RowHandle, $"{satir.Ad}\n{satir.Aciklama}");
        }
    }

    private void SatirHucresiCiziliyor(object? gonderen, RowCellCustomDrawEventArgs e)
    {
        if (_tema is null || urunGorunumu.GetRow(e.RowHandle) is not UrunSatiri satir)
        {
            return;
        }
        var palet = _tema.Etkin;
        var bayrak = TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
        if (e.Column == sutunAd)
        {
            e.Appearance.FillRectangle(e.Cache, e.Bounds);
            using var kalin = new Font(e.Appearance.Font, FontStyle.Bold);
            using var kucuk = YaziBoyutu.Kucuk(e.Appearance.Font, FontStyle.Regular);
            var yarim = e.Bounds.Height / 2;
            var ust = new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 4, e.Bounds.Width - 16, yarim - 2);
            var alt = new Rectangle(e.Bounds.X + 10, e.Bounds.Y + yarim, e.Bounds.Width - 16, yarim - 4);
            TextRenderer.DrawText(e.Graphics, satir.Ad, kalin, ust, palet.Baslik, bayrak | TextFormatFlags.Bottom);
            TextRenderer.DrawText(e.Graphics, satir.Aciklama, kucuk, alt, palet.IkincilMetin, bayrak | TextFormatFlags.Top);
            e.Handled = true;
        }
        else if (e.Column == sutunDurum)
        {
            e.Appearance.FillRectangle(e.Cache, e.Bounds);
            if (satir.Durum == StokDurumu.Normal)
            {
                TextRenderer.DrawText(e.Graphics, satir.DurumMetni, e.Appearance.Font, new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height), palet.IkincilMetin, bayrak);
                e.Handled = true;
                return;
            }
            var renk = satir.Durum == StokDurumu.MiadiYaklasiyor ? DurumRengi.Uyari : DurumRengi.Risk;
            var cift = _tema.DurumRenginiGetir(renk);
            using var rozetFontu = YaziBoyutu.Kucuk(e.Appearance.Font, FontStyle.Bold);
            var olcu = TextRenderer.MeasureText(e.Graphics, satir.DurumMetni, rozetFontu, Size.Empty, TextFormatFlags.NoPadding);
            var yukseklik = olcu.Height + 8;
            var rozet = new Rectangle(e.Bounds.X + 8, e.Bounds.Y + (e.Bounds.Height - yukseklik) / 2, Math.Min(e.Bounds.Width - 12, olcu.Width + 20), yukseklik);
            var onceki = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var yol = new GraphicsPath())
            using (var firca = new SolidBrush(cift.Zemin))
            {
                var cap = rozet.Height;
                yol.AddArc(rozet.X, rozet.Y, cap, cap, 90, 180);
                yol.AddArc(rozet.Right - cap, rozet.Y, cap, cap, 270, 180);
                yol.CloseFigure();
                e.Graphics.FillPath(firca, yol);
            }
            e.Graphics.SmoothingMode = onceki;
            TextRenderer.DrawText(e.Graphics, satir.DurumMetni, rozetFontu, rozet, cift.Yazi, bayrak | TextFormatFlags.HorizontalCenter);
            e.Handled = true;
        }
    }
}
