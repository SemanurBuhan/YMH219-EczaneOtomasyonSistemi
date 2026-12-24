using Liganta.Core.Isler;
using DevExpress.XtraGrid.Views.Grid;
using Liganta.Core.Fiyatlar;
using Liganta.UI.Menu;
using Liganta.UI.Tema;
using Liganta.UI.Ortak;

namespace Liganta.UI.Ekranlar.FiyatOnayi;

public partial class FiyatOnayiEkrani : UserControl, IFiyatOnayiGorunumu, IEkranKisayollari
{
    private readonly TemaYoneticisi? _tema;
    private IsTakipcisi? _isler;
    private FiyatOnayiSunucusu? _sunucu;
    private bool _tumuSecili = true;

    public FiyatOnayiEkrani()
        : this(null)
    {
    }

    public FiyatOnayiEkrani(TemaYoneticisi? tema)
    {
        _tema = tema;
        InitializeComponent();
        BaslikPaneliYerlesimi.Bagla(baslikPaneli);
        if (_tema is not null)
        {
            _tema.TemaDegisti += TemaDegisti;
            AnaDugmeBicimi.Uygula(onayDugmesi, _tema.Etkin);
        }
    }

    public void SunucuBagla(FiyatOnayiSunucusu sunucu, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(sunucu);
        ArgumentNullException.ThrowIfNull(isler);
        _sunucu = sunucu;
        _isler = isler;
    }

    public void YukleniyorGoster(bool yukleniyor)
    {
        if (IsDisposed)
        {
            return;
        }
        if (yukleniyor)
        {
            degisenGorunumu.ShowLoadingPanel();
        }
        else
        {
            degisenGorunumu.HideLoadingPanel();
        }
    }

    public void MetniGoster(string metin)
    {
        if (!IsDisposed)
        {
            metinKutusu.Text = metin;
        }
    }

    public void DegisenleriGoster(IReadOnlyList<FiyatDegisiklikSatiri> satirlar)
    {
        if (IsDisposed)
        {
            return;
        }
        degisenTablosu.DataSource = satirlar;
        ParaSutunlari.Sigdir((DevExpress.XtraGrid.Views.Grid.GridView)degisenTablosu.MainView);
        _tumuSecili = satirlar.Count > 0;
        TumunuSecDugmesiniAyarla();
    }

    public void BulunamayanlariGoster(IReadOnlyList<BulunamayanUrunSatiri> satirlar)
    {
        if (IsDisposed)
        {
            return;
        }
        bulunamayanTablosu.DataSource = satirlar;
        ParaSutunlari.Sigdir((DevExpress.XtraGrid.Views.Grid.GridView)bulunamayanTablosu.MainView);
        bulunamayanSayfasi.Caption = $"Listede bulunamayan ürünler ({satirlar.Count})";
    }

    public void OkumaHatalariniGoster(IReadOnlyList<FiyatListesiOkumaHatasi> hatalar)
    {
        if (IsDisposed)
        {
            return;
        }
        hataTablosu.DataSource = hatalar;
        hataSayfasi.Caption = $"Okuma hataları ({hatalar.Count})";
        if (hatalar.Count > 0)
        {
            sekmeler.SelectedPage = hataSayfasi;
        }
        else
        {
            sekmeler.SelectedPage = bulunamayanSayfasi;
        }
    }

    public void SecimiYenile()
    {
        if (!IsDisposed)
        {
            degisenGorunumu.RefreshData();
        }
    }

    public void SecimOzetiniGoster(int seciliSayisi, int toplamSayisi)
    {
        if (IsDisposed)
        {
            return;
        }
        secimOzetiEtiketi.Text = toplamSayisi == 0
            ? "Değişen fiyat yok"
            : $"{toplamSayisi} değişiklikten {seciliSayisi} tanesi onaya seçili";
        onayDugmesi.Text = seciliSayisi > 0 ? $"{seciliSayisi} ürünü onayla" : "Seçilenleri onayla";
        tumunuSecDugmesi.Enabled = toplamSayisi > 0;
        _tumuSecili = toplamSayisi > 0 && seciliSayisi == toplamSayisi;
        TumunuSecDugmesiniAyarla();
    }

    public bool OnayIste(string metin, string onayMetni) => Ortak.OnayPenceresi.Sor(FindForm(), metin, onayMetni);

    public void MesajGoster(string mesaj, DurumRengi renk)
    {
        if (IsDisposed)
        {
            return;
        }
        mesajEtiketi.Text = mesaj;
        if (_tema is not null)
        {
            var cift = _tema.DurumRenginiGetir(renk);
            mesajEtiketi.Appearance.BackColor = cift.Zemin;
            mesajEtiketi.Appearance.ForeColor = cift.Yazi;
            mesajEtiketi.Appearance.Options.UseBackColor = true;
            mesajEtiketi.Appearance.Options.UseForeColor = true;
        }
    }

    public void EylemleriAyarla(bool mesgul, bool onaylanabilir)
    {
        if (IsDisposed)
        {
            return;
        }
        dosyaDugmesi.Enabled = !mesgul;
        karsilastirDugmesi.Enabled = !mesgul;
        onayDugmesi.Enabled = onaylanabilir;
    }

    public bool KisayolIsle(Keys tus)
    {
        switch (tus)
        {
            case Keys.F2 when dosyaDugmesi.Enabled:
                DosyaDugmesiTiklandi(this, EventArgs.Empty);
                return true;
            case Keys.F3 when karsilastirDugmesi.Enabled:
                KarsilastirDugmesiTiklandi(this, EventArgs.Empty);
                return true;
            case Keys.F6 when onayDugmesi.Enabled:
                OnayDugmesiTiklandi(this, EventArgs.Empty);
                return true;
            default:
                return false;
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (_sunucu is not null && !DesignMode)
        {
            _sunucu.Baslat();
        }
    }

    protected override bool ProcessCmdKey(ref Message mesaj, Keys tus) =>
        KisayolIsle(tus) || base.ProcessCmdKey(ref mesaj, tus);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_tema is not null)
            {
                _tema.TemaDegisti -= TemaDegisti;
            }
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void TumunuSecDugmesiniAyarla() => tumunuSecDugmesi.Text = _tumuSecili ? "Tümünü kaldır" : "Tümünü seç";

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        degisenGorunumu.RefreshData();
        if (_tema is not null)
        {
            AnaDugmeBicimi.Uygula(onayDugmesi, _tema.Etkin);
        }
    }

    private void DosyaDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is not { } sunucu)
        {
            return;
        }
        using var diyalog = new OpenFileDialog
        {
            Title = "Depo fiyat listesini seçin",
            Filter = "Fiyat listesi (*.csv;*.txt)|*.csv;*.txt|Tüm dosyalar (*.*)|*.*",
            CheckFileExists = true
        };
        if (diyalog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            var dosya = diyalog.FileName;
            _isler?.Baslat(iptal => sunucu.DosyaIleKarsilastirAsync(dosya, iptal), "karsilastir");
        }
    }

    private void KarsilastirDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            var metin = metinKutusu.Text;
            _isler?.Baslat(iptal => sunucu.KarsilastirAsync(metin, iptal), "karsilastir");
        }
    }

    private void OnayDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        if (_sunucu is { } sunucu)
        {
            degisenGorunumu.CloseEditor();
            _isler?.Baslat(iptal => sunucu.OnaylaAsync(iptal), "onayla");
        }
    }

    private void TumunuSecDugmesiTiklandi(object? gonderen, EventArgs e)
    {
        degisenGorunumu.CloseEditor();
        _sunucu?.TumunuSec(!_tumuSecili);
    }

    private void SecimKutusuDegisti(object? gonderen, EventArgs e)
    {
        degisenGorunumu.PostEditor();
        _sunucu?.SecimDegisti();
    }

    private void DegisenHucreBoyaniyor(object? gonderen, RowCellStyleEventArgs e)
    {
        if (_tema is null || (e.Column != sutunFark && e.Column != sutunYuzde) || degisenGorunumu.GetRow(e.RowHandle) is not FiyatDegisiklikSatiri satir)
        {
            return;
        }
        var cift = _tema.DurumRenginiGetir(satir.ArtisMi ? DurumRengi.Uyari : DurumRengi.Bilgi);
        e.Appearance.BackColor = cift.Zemin;
        e.Appearance.ForeColor = cift.Yazi;
        e.Appearance.Options.UseBackColor = true;
        e.Appearance.Options.UseForeColor = true;
    }
}
