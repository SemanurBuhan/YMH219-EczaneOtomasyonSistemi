using DevExpress.XtraEditors;
using Liganta.Core.Gunluk;
using Liganta.UI.Kaynaklar;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;

namespace Liganta.UI.Ekranlar.Acilis;

public sealed class AcilisEkrani : XtraForm
{
    public const string UzunSurerNotu = "İlk açılış bir dakika kadar sürebilir, sonrakiler birkaç saniyede biter.";

    private readonly Func<IProgress<string>, CancellationToken, Task> _is;
    private readonly CancellationTokenSource _iptal = new();
    private readonly PictureEdit _amblem = new();
    private readonly LabelControl _baslik = new() { Text = "Liganta" };
    private readonly LabelControl _durum = new() { Text = "Açılıyor" };
    private readonly LabelControl _not = new() { Text = UzunSurerNotu };
    private readonly MarqueeProgressBarControl _cubuk = new();
    private readonly SimpleButton _yeniden = new() { Text = "Yeniden dene", Visible = false };
    private readonly SimpleButton _kapat = new() { Text = "Kapat", Visible = false };
    private readonly TemaPaleti _palet;
    private bool _calisiyor;

    public AcilisEkrani(TemaPaleti palet, Func<IProgress<string>, CancellationToken, Task> isi)
    {
        ArgumentNullException.ThrowIfNull(palet);
        ArgumentNullException.ThrowIfNull(isi);
        _palet = palet;
        _is = isi;
        Text = "Liganta açılıyor";
        AllowFormSkin = false;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        ShowInTaskbar = true;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? Icon;
        Appearance.BackColor = palet.Yuzey;
        Appearance.Options.UseBackColor = true;

        _amblem.Properties.ShowMenu = false;
        _amblem.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _amblem.Properties.Appearance.BackColor = palet.Yuzey;
        _amblem.TabStop = false;
        EtiketAyarla(_baslik, new Font("Segoe UI Variable Display", 18F, FontStyle.Bold), palet.Baslik);
        EtiketAyarla(_durum, new Font("Segoe UI", 10F), palet.Metin);
        EtiketAyarla(_not, new Font("Segoe UI", 10F), palet.IkincilMetin);
        _cubuk.Properties.MarqueeAnimationSpeed = 40;
        AnaDugmeBicimi.Uygula(_yeniden, palet);
        _yeniden.Click += async (_, _) => await CalistirAsync();
        _kapat.Click += (_, _) => Close();
        Controls.AddRange([_amblem, _baslik, _durum, _cubuk, _not, _yeniden, _kapat]);
        Yerlestir();
    }

    public Exception? SonHata { get; private set; }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await CalistirAsync();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        Yerlestir();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_calisiyor)
        {
            _iptal.Cancel();
            e.Cancel = e.CloseReason == CloseReason.UserClosing;
        }
        base.OnFormClosing(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var kalem = new Pen(_palet.Cizgi);
        e.Graphics.DrawRectangle(kalem, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            (_amblem.EditValue as Image)?.Dispose();
            _iptal.Dispose();
        }
        base.Dispose(disposing);
    }

    private static void EtiketAyarla(LabelControl etiket, Font yazi, Color renk)
    {
        etiket.AutoSizeMode = LabelAutoSizeMode.None;
        etiket.Appearance.Font = yazi;
        etiket.Appearance.Options.UseFont = true;
        etiket.Appearance.ForeColor = renk;
        etiket.Appearance.Options.UseForeColor = true;
        etiket.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        etiket.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
    }

    private async Task CalistirAsync()
    {
        if (_calisiyor)
        {
            return;
        }
        _calisiyor = true;
        SonHata = null;
        _durum.Text = "Açılıyor";
        _not.Text = UzunSurerNotu;
        HataDuzeni(false);
        var ilerleme = new Progress<string>(metin =>
        {
            if (_calisiyor && !IsDisposed)
            {
                _durum.Text = metin + "...";
            }
        });
        try
        {
            await Task.Run(() => _is(ilerleme, _iptal.Token));
            _calisiyor = false;
            DialogResult = DialogResult.OK;
        }
        catch (OperationCanceledException) when (_iptal.IsCancellationRequested)
        {
            _calisiyor = false;
            DialogResult = DialogResult.Cancel;
        }
        catch (Exception hata)
        {
            _calisiyor = false;
            SonHata = hata;
            HataYoneticisi.Gunluge("Açılış", hata);
            if (_iptal.IsCancellationRequested)
            {
                DialogResult = DialogResult.Cancel;
                return;
            }
            _durum.Text = KullaniciHataMesaji.AcilisMesaji;
            _not.Text = $"Ayrıntı: {HassasBilgiTemizleyici.Temizle(hata.GetBaseException().Message)}\nGünlük klasörü: {HataYoneticisi.GunlukKlasoru}";
            HataDuzeni(true);
        }
    }

    private void HataDuzeni(bool hata)
    {
        _cubuk.Visible = !hata;
        _yeniden.Visible = hata;
        _kapat.Visible = hata;
        Yerlestir();
        if (hata)
        {
            _yeniden.Focus();
        }
    }

    private void Yerlestir()
    {
        int Ol(int piksel) => Olcu.Ol(this, piksel);
        var genislik = Ol(520);
        var kenar = Ol(32);
        var ic = genislik - kenar * 2;
        var amblem = Ol(48);
        _amblem.SetBounds(kenar, kenar, amblem, amblem);
        if ((_amblem.EditValue as Image)?.Width != amblem)
        {
            var eski = _amblem.EditValue as Image;
            _amblem.EditValue = Simgeler.CerceveliAmblem(amblem);
            eski?.Dispose();
        }
        var baslikYuksekligi = Olcu.SatirYuksekligi(Olcu.Yazi(_baslik));
        _baslik.SetBounds(kenar + amblem + Ol(16), kenar + (amblem - baslikYuksekligi) / 2, ic - amblem - Ol(16), baslikYuksekligi);
        var y = kenar + amblem + Ol(24);
        _durum.SetBounds(kenar, y, ic, Olcu.Yukseklik(_durum, ic));
        y = _durum.Bottom + Ol(12);
        if (_cubuk.Visible || !_yeniden.Visible)
        {
            _cubuk.SetBounds(kenar, y, ic, Ol(8));
            y = _cubuk.Bottom + Ol(12);
        }
        _not.SetBounds(kenar, y, ic, Olcu.Yukseklik(_not, ic));
        y = _not.Bottom + kenar;
        if (_yeniden.Visible)
        {
            var yukseklik = Olcu.DugmeYuksekligi(_yeniden);
            var ana = Olcu.DugmeGenisligi(_yeniden);
            var ikinci = Olcu.DugmeGenisligi(_kapat);
            y = _not.Bottom + Ol(20);
            _yeniden.SetBounds(genislik - kenar - ana, y, ana, yukseklik);
            _kapat.SetBounds(_yeniden.Left - Ol(8) - ikinci, y, ikinci, yukseklik);
            y += yukseklik + kenar;
        }
        var merkez = new Point(Left + Width / 2, Top + Height / 2);
        ClientSize = new Size(genislik, y);
        if (IsHandleCreated)
        {
            Location = new Point(merkez.X - Width / 2, merkez.Y - Height / 2);
        }
        Invalidate();
    }
}
